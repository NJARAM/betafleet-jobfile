using BetaFleet.Api.Data;
using BetaFleet.Api.Domain;
using BetaFleet.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BetaFleet.Api.Endpoints;

public record CreateFmRequest(string JobId, string RouteCode, string? TruckReg, string? TrailerReg, int? DriverId);
public record FmLineEdit(int Id, decimal Requested, string? Reason);
public record UpdateFmRequest(string? TruckReg, string? TrailerReg, int? DriverId, bool ClearDriver, List<FmLineEdit>? Lines);
public record DecisionRequest(string? Comment);
public record DisburseRequest(string PayRef, string? PayMethod);
public record TripUpdateRequest(int ProgressPct, string Place, int SpeedKmh, string? Status, string? Eta);
public record PodRequest(string SignedBy);

public static class TransitEndpoints
{
    public static void MapTransit(this RouteGroupBuilder api)
    {
        var routes = api.MapGroup("/routes").WithTags("Route master");
        routes.MapGet("/", async (AppDb db) =>
        {
            var list = await db.Routes.Include(r => r.Origin).Include(r => r.Destination).Include(r => r.VehicleType)
                .Include(r => r.CostLines).ThenInclude(l => l.CostItem).Include(r => r.Stops).ThenInclude(s => s.Location)
                .Where(r => r.Active).OrderBy(r => r.Code).AsSplitQuery().ToListAsync();
            return list.Select(r =>
            {
                var lines = r.CostLines.OrderBy(l => l.CostItem!.SortOrder).Select(l => new { Code = l.CostItemCode, l.CostItem!.Name, l.CostItem.Basis, l.Qty, l.Rate, Unit = l.CostItem.UnitLabel, Standard = Math.Round(l.Qty * l.Rate, 2) }).ToList();
                return new
                {
                    Route = new
                    {
                        r.Code, r.Name, r.Via, r.OutKm, r.ReturnKm, r.Days, Type = r.RouteType, VehicleClass = r.VehicleType!.Name, Origin = r.Origin!.Name, Destination = r.Destination!.Name,
                        Borders = lines.Where(l => l.Code == "BORD").Sum(l => l.Qty), Escort = r.EscortRequired, r.EffectiveFrom, r.ReviewOn, r.Version
                    },
                    Lines = lines, Total = lines.Sum(l => l.Standard),
                    Stops = r.Stops.OrderBy(s => s.Seq).Select(s => new { s.Location!.Name, Pct = s.PctOfRoute })
                };
            });
        });

        var fm = api.MapGroup("/filling-masters").WithTags("Filling masters");
        fm.MapGet("/", async (AppDb db) =>
        {
            var so = await db.ShipmentOrders.Where(s => s.FillingMasterId != null).ToDictionaryAsync(s => s.FillingMasterId!, s => s.Id);
            return (await FmQuery(db).OrderByDescending(f => f.Id).ToListAsync()).Select(f => Summary(f, so.GetValueOrDefault(f.Id)));
        });
        fm.MapGet("/{id}", Detail);
        fm.MapPost("/", Create);
        fm.MapPut("/{id}", Update);
        fm.MapPost("/{id}/submit", Submit);
        fm.MapPost("/{id}/approve", Approve);
        fm.MapPost("/{id}/reject", Reject);
        fm.MapPost("/{id}/disburse", Disburse);
        fm.MapPost("/{id}/convert", Convert);
        api.MapGet("/fit-check", async (AppDb db, AppSettings s, string truck, string? trailer, int driverId) => await FleetRules.FitChecks(db, s, truck, trailer, driverId)).WithTags("Filling masters");

        var so = api.MapGroup("/shipments").WithTags("Shipment orders & tracking");
        so.MapGet("/", async (AppDb db, HttpContext ctx, int? driverId) =>
        {
            var a = Actor.From(ctx);
            if (a.Role == Roles.Driver) driverId = a.DriverId ?? -1; // drivers only ever see their own trips
            var list = await ShipmentQuery(db).Where(s => driverId == null || s.DriverId == driverId).OrderByDescending(s => s.Id).ToListAsync();
            return list.Select(ShipmentRow);
        });
        so.MapPut("/{id}/position", UpdatePosition);
        so.MapPost("/{id}/pod", Pod);
        api.MapGet("/tracking/alerts", async (AppDb db) => await db.TrackingAlerts.OrderByDescending(a => a.At)
            .Select(a => new { a.Id, a.Severity, a.Kind, a.Text, a.ShipmentOrderId, a.ShipmentOrder!.JobId, a.At }).ToListAsync()).WithTags("Shipment orders & tracking");
    }

    public static IQueryable<ShipmentOrder> ShipmentQuery(AppDb db) =>
        db.ShipmentOrders.Include(s => s.Driver).Include(s => s.Route).ThenInclude(r => r!.Stops).ThenInclude(st => st.Location).AsSplitQuery();

    public static object ShipmentRow(ShipmentOrder s) => new
    {
        s.Id, s.JobId, s.FillingMasterId, Truck = s.TruckReg, Driver = s.Driver!.Name, s.DriverId, s.RouteCode, s.ProgressPct, s.Place, s.SpeedKmh, s.Eta, s.Status,
        s.GpsKm, StandardKm = s.Route!.OutKm, s.DeliveredAt, s.PodSignedBy,
        Stops = s.Route.Stops.OrderBy(x => x.Seq).Select(x => new { x.Location!.Name, Pct = x.PctOfRoute })
    };

    static IQueryable<FillingMaster> FmQuery(AppDb db) => db.FillingMasters.Include(f => f.Lines).ThenInclude(l => l.CostItem).Include(f => f.Driver).AsSplitQuery();

    static object Summary(FillingMaster f, string? shipmentOrderId)
    {
        var std = f.Lines.Sum(l => l.Standard); var req = f.Lines.Sum(l => l.Requested);
        return new
        {
            f.Id, f.JobId, f.TruckRequest, Truck = f.TruckReg, Trailer = f.TrailerReg, Driver = f.Driver?.Name, f.DriverId, f.RouteCode, f.Status, f.PayRef,
            ShipmentOrderId = shipmentOrderId, Standard = std, Requested = req, VariancePct = RouteRules.VariancePct(std, req)
        };
    }

    static async Task<IResult> Detail(AppDb db, AppSettings settings, string id)
    {
        var f = await FmQuery(db).FirstOrDefaultAsync(x => x.Id == id);
        if (f is null) return Results.NotFound();
        var job = await db.Jobs.Include(j => j.Customer).FirstAsync(j => j.Id == f.JobId);
        var tol = await settings.Dec(AppSettings.FmTolerancePct);
        var so = await db.ShipmentOrders.Where(s => s.FillingMasterId == id).Select(s => s.Id).FirstOrDefaultAsync();
        return Results.Ok(new
        {
            Summary = new
            {
                f.Id, f.JobId, f.TruckRequest, Truck = f.TruckReg, Trailer = f.TrailerReg, Driver = f.Driver?.Name, f.DriverId, f.RouteCode, f.Status, f.PayRef, ShipmentOrderId = so,
                Standard = f.Lines.Sum(l => l.Standard), Requested = f.Lines.Sum(l => l.Requested), VariancePct = RouteRules.VariancePct(f.Lines.Sum(l => l.Standard), f.Lines.Sum(l => l.Requested))
            },
            Customer = job.Customer.Name, f.PayMethod, f.Comment, Flow = FmStatus.Flow, Tolerance = tol,
            Lines = f.Lines.OrderBy(l => l.CostItem!.SortOrder).Select(l =>
            {
                var v = RouteRules.VariancePct(l.Standard, l.Requested);
                return new { l.Id, Code = l.CostItemCode, l.CostItem!.Name, l.CostItem.Basis, l.Qty, l.Rate, UnitLabel = l.CostItem.UnitLabel, l.Standard, l.Requested, l.Reason, VariancePct = v, Over = Math.Abs(v) > tol };
            }),
            FitChecks = await FleetRules.FitChecks(db, settings, f.TruckReg, f.TrailerReg, f.DriverId),
            History = await db.History("FillingMaster", id)
        });
    }

    static async Task<IResult> Create(AppDb db, HttpContext ctx, CreateFmRequest r)
    {
        var actor = Actor.From(ctx);
        actor.Require(Roles.Clerk);
        var job = await db.Jobs.Include(j => j.Legs).FirstOrDefaultAsync(j => j.Id == r.JobId) ?? throw new DomainException("Job not found.", 404);
        if (!job.Legs.Any(l => l.UnitCode == Units.Transit)) throw new DomainException("This job has no Transit Transport leg.");
        var route = await db.Routes.Get(r.RouteCode, "Route");
        if (!route.Active) throw new DomainException("This route is inactive.", 400);
        var lines = await RouteRules.Lines(db, route.Code);
        if (lines.Count == 0) throw new DomainException($"Route {route.Code} has no cost lines. Set them up under Master data → Route cost lines.");
        var id = await db.NextNumber("FM", $"FM-{Clock.Today.Year}-", 4);
        var f = new FillingMaster { Id = id, JobId = job.Id, RouteCode = route.Code, TruckRequest = await db.NextNumber("TR", $"TR-{Clock.Today.Year}-", 4), TruckReg = r.TruckReg, TrailerReg = r.TrailerReg, DriverId = r.DriverId };
        f.Lines.AddRange(lines.Select(l =>
        {
            var std = Math.Round(l.Qty * l.Rate, 2);
            return new FmLine { FillingMasterId = id, CostItemCode = l.CostItemCode, Qty = l.Qty, Rate = l.Rate, Standard = std, Requested = std };
        }));
        db.FillingMasters.Add(f);
        db.Log("FillingMaster", id, actor, $"Created; expense lines loaded from route {route.Code} v{route.Version}");
        await db.SaveChangesAsync();
        return Results.Created($"/api/filling-masters/{id}", new { id });
    }

    static async Task<FillingMaster> Load(AppDb db, string id) =>
        await db.FillingMasters.Include(x => x.Lines).ThenInclude(l => l.CostItem).FirstOrDefaultAsync(x => x.Id == id) ?? throw new DomainException("Filling master not found", 404);

    static async Task<IResult> Update(AppDb db, HttpContext ctx, string id, UpdateFmRequest r)
    {
        var actor = Actor.From(ctx);
        actor.Require(Roles.Clerk);
        var f = await Load(db, id);
        if (f.Status is not (FmStatus.Draft or FmStatus.Rejected)) throw new DomainException($"Only a draft or rejected filling master can be edited (this one is {f.Status}).");
        if (r.TruckReg is not null) f.TruckReg = r.TruckReg == "" ? null : r.TruckReg;
        if (r.TrailerReg is not null) f.TrailerReg = r.TrailerReg == "" ? null : r.TrailerReg;
        if (r.DriverId is not null || r.ClearDriver) f.DriverId = r.ClearDriver ? null : r.DriverId;
        foreach (var e in r.Lines ?? [])
        {
            var l = f.Lines.FirstOrDefault(x => x.Id == e.Id) ?? throw new DomainException($"Line {e.Id} not on this filling master.", 400);
            if (e.Requested < 0) throw new DomainException("Amounts cannot be negative.", 400);
            l.Requested = e.Requested; l.Reason = e.Reason?.Trim() ?? "";
        }
        db.Log("FillingMaster", id, actor, "Edited assignment / requested amounts");
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    static async Task<IResult> Submit(AppDb db, AppSettings settings, HttpContext ctx, string id)
    {
        var actor = Actor.From(ctx);
        actor.Require(Roles.Clerk);
        var f = await Load(db, id);
        if (f.Status is not (FmStatus.Draft or FmStatus.Rejected)) throw new DomainException("Already submitted.");
        if (string.IsNullOrEmpty(f.TruckReg) || string.IsNullOrEmpty(f.TrailerReg) || f.DriverId is null) throw new DomainException("Assign truck, trailer and driver before submitting.");
        var tol = await settings.Dec(AppSettings.FmTolerancePct);
        var missing = f.Lines.Where(l => Math.Abs(RouteRules.VariancePct(l.Standard, l.Requested)) > tol && string.IsNullOrWhiteSpace(l.Reason)).Select(l => l.CostItem!.Name).ToList();
        if (missing.Count > 0) throw new DomainException($"Give a reason for lines more than {tol}% off standard: {string.Join(", ", missing)}.");
        await FleetRules.EnsureFit(db, settings, f.TruckReg, f.TrailerReg, f.DriverId);
        f.Status = FmStatus.Pending;
        db.Log("FillingMaster", id, actor, $"Submitted for approval · requested ${f.Lines.Sum(l => l.Requested):N2}");
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    static async Task<IResult> Approve(AppDb db, AppSettings settings, HttpContext ctx, string id, DecisionRequest r)
    {
        var actor = Actor.From(ctx);
        actor.Require(Roles.OpsManager);
        var f = await Load(db, id);
        if (f.Status != FmStatus.Pending) throw new DomainException("Only a pending filling master can be approved.");
        await FleetRules.EnsureFit(db, settings, f.TruckReg, f.TrailerReg, f.DriverId);
        f.Status = FmStatus.Approved; f.Comment = r.Comment;
        db.Log("FillingMaster", id, actor, "Approved — released to Finance" + (r.Comment is { Length: > 0 } c ? $" · {c}" : ""));
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    static async Task<IResult> Reject(AppDb db, HttpContext ctx, string id, DecisionRequest r)
    {
        var actor = Actor.From(ctx);
        actor.Require(Roles.OpsManager);
        if (string.IsNullOrWhiteSpace(r.Comment)) throw new DomainException("Say why it is rejected so the clerk can fix it.", 400);
        var f = await Load(db, id);
        if (f.Status != FmStatus.Pending) throw new DomainException("Only a pending filling master can be rejected.");
        f.Status = FmStatus.Rejected; f.Comment = r.Comment;
        db.Log("FillingMaster", id, actor, $"Rejected · {r.Comment}");
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    static async Task<IResult> Disburse(AppDb db, HttpContext ctx, string id, DisburseRequest r)
    {
        var actor = Actor.From(ctx);
        actor.Require(Roles.Finance);
        if (string.IsNullOrWhiteSpace(r.PayRef)) throw new DomainException("Enter the EFT / fuel-card reference.", 400);
        var f = await Load(db, id);
        if (f.Status != FmStatus.Approved) throw new DomainException("Finance can only disburse an approved filling master.");
        f.Status = FmStatus.Disbursed; f.PayRef = r.PayRef.Trim(); if (r.PayMethod is { Length: > 0 }) f.PayMethod = r.PayMethod;
        db.Log("FillingMaster", id, actor, $"Disbursed ${f.Lines.Sum(l => l.Requested):N2} · {f.PayRef}");
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    static async Task<IResult> Convert(AppDb db, AppSettings settings, HttpContext ctx, string id)
    {
        var actor = Actor.From(ctx);
        actor.Require(Roles.Clerk, Roles.OpsManager);
        var f = await Load(db, id);
        if (f.Status != FmStatus.Disbursed) throw new DomainException("Convert after Finance has disbursed the trip funds.");
        await FleetRules.EnsureFit(db, settings, f.TruckReg, f.TrailerReg, f.DriverId);
        var route = await db.Routes.Include(r => r.Stops).ThenInclude(s => s.Location).FirstAsync(r => r.Code == f.RouteCode);
        var soId = await db.NextNumber("SO", $"SO-{Clock.Today.Year}-", 4);
        db.ShipmentOrders.Add(new ShipmentOrder
        {
            Id = soId, JobId = f.JobId, FillingMasterId = f.Id, TruckReg = f.TruckReg!, DriverId = f.DriverId!.Value, RouteCode = f.RouteCode,
            Status = "Loading", Place = route.Stops.OrderBy(s => s.Seq).FirstOrDefault()?.Location?.Name ?? "", Eta = Clock.Today.AddDays(route.Days).ToString("dd MMM")
        });
        f.Status = FmStatus.Converted;
        var veh = await db.Vehicles.Get(f.TruckReg!, "Vehicle");
        veh.Status = "On trip";
        var job = await JobRules.LoadForUpdate(db, f.JobId);
        var leg = job.Legs.FirstOrDefault(l => l.UnitCode == Units.Transit);
        if (leg is not null) { leg.Status = "In transit"; leg.ProgressPct = Math.Max(leg.ProgressPct, 20); }
        var driverName = (await db.Drivers.FindAsync(f.DriverId))!.Name;
        db.AddTimeline(f.JobId, Units.Transit, $"Truck dispatched · {soId}", $"{f.TruckReg} · {driverName} · {route.Name}");
        await JobRules.RecomputeAsync(db, job);
        db.Log("FillingMaster", id, actor, $"Converted to shipment order {soId}");
        await db.SaveChangesAsync();
        return Results.Ok(new { shipmentOrderId = soId });
    }

    static async Task<ShipmentOrder> LoadTrip(AppDb db, Actor actor, string id)
    {
        var s = await db.ShipmentOrders.Include(x => x.Route).Include(x => x.Driver).FirstOrDefaultAsync(x => x.Id == id) ?? throw new DomainException("Shipment order not found.", 404);
        if (actor.Role == Roles.Driver && s.DriverId != actor.DriverId) throw new DomainException("This trip is assigned to another driver.", 403);
        return s;
    }

    static async Task<IResult> UpdatePosition(AppDb db, AppSettings settings, HttpContext ctx, string id, TripUpdateRequest r)
    {
        var actor = Actor.From(ctx);
        actor.Require(Roles.Driver, Roles.Clerk, Roles.OpsManager);
        var s = await LoadTrip(db, actor, id);
        if (s.DeliveredAt is not null) throw new DomainException("Trip already delivered.");
        var limit = await settings.Int(AppSettings.SpeedLimitKmh);
        s.ProgressPct = Math.Clamp(r.ProgressPct, 0, 99); s.Place = r.Place; s.SpeedKmh = r.SpeedKmh; s.GpsKm = (int)(s.Route!.OutKm * s.ProgressPct / 100.0);
        if (r.Eta is { Length: > 0 }) s.Eta = r.Eta;
        s.Status = r.Status ?? (r.SpeedKmh > limit ? "Speeding" : r.SpeedKmh == 0 ? "Stopped" : "On route");
        if (s.Status == "Speeding")
            db.TrackingAlerts.Add(new TrackingAlert { Severity = "warn", Kind = "Speeding", Text = $"{s.TruckReg} at {r.SpeedKmh} km/h (limit {limit}) near {r.Place}", ShipmentOrderId = id, At = DateTimeOffset.UtcNow });
        db.Log("Shipment", id, actor, $"Position {r.Place} · {s.ProgressPct}% · {r.SpeedKmh} km/h");
        await db.SaveChangesAsync();
        return Results.Ok(new { s.Id, s.Status, s.ProgressPct, s.Place });
    }

    static async Task<IResult> Pod(AppDb db, HttpContext ctx, string id, PodRequest r)
    {
        var actor = Actor.From(ctx);
        actor.Require(Roles.Driver, Roles.Clerk, Roles.OpsManager);
        if (string.IsNullOrWhiteSpace(r.SignedBy)) throw new DomainException("Enter the name of the person who signed the POD.", 400);
        var s = await LoadTrip(db, actor, id);
        if (s.DeliveredAt is not null) throw new DomainException("POD already captured.");
        s.DeliveredAt = DateTimeOffset.UtcNow; s.PodSignedBy = r.SignedBy.Trim(); s.ProgressPct = 100; s.Status = "Delivered"; s.SpeedKmh = 0; s.GpsKm = s.Route!.OutKm;
        s.Place = (await db.Locations.FindAsync(s.Route.DestinationId))?.Name ?? s.Place;
        var veh = await db.Vehicles.FindAsync(s.TruckReg);
        if (veh is not null) veh.Status = "Available";

        var job = await JobRules.LoadForUpdate(db, s.JobId);
        var allSo = await db.ShipmentOrders.Where(x => x.JobId == s.JobId).ToListAsync();
        var leg = job.Legs.FirstOrDefault(l => l.UnitCode == Units.Transit);
        var allDelivered = allSo.All(x => x.DeliveredAt is not null);
        if (leg is not null)
        {
            leg.ProgressPct = allDelivered ? 100 : Math.Max(leg.ProgressPct, (int)allSo.Average(x => x.ProgressPct));
            leg.Status = allDelivered ? "Completed" : $"{allSo.Count(x => x.DeliveredAt != null)} of {allSo.Count} delivered";
        }
        // Freight is billed on POD: once every truck is delivered, transit charges become ready to invoice.
        if (allDelivered)
            foreach (var c in job.Charges.Where(c => c.UnitCode == Units.Transit && c.Status == "Awaiting POD")) c.Status = "Ready";
        db.AddTimeline(s.JobId, Units.Transit, $"Delivered · POD captured · {s.Id}", $"{s.TruckReg} · signed by {s.PodSignedBy}");
        await JobRules.RecomputeAsync(db, job);
        db.Log("Shipment", id, actor, $"POD captured · signed by {s.PodSignedBy}");
        await db.SaveChangesAsync();
        return Results.Ok(new { s.Id, s.Status });
    }
}
