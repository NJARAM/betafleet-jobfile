using BetaFleet.Api.Data;
using BetaFleet.Api.Domain;
using BetaFleet.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BetaFleet.Api.Endpoints;

public record RenewDocRequest(DateOnly ExpiresOn, string Reference);
public record RecordDocRequest(int DocTypeId, string? VehicleReg, int? DriverId, DateOnly ExpiresOn, string Reference);
public record DefectInput(int InspectionItemId, string? Note);
public record CreateInspectionRequest(string VehicleReg, string Type, int OdometerKm, List<DefectInput> Defects);
public record TaskUpdateRequest(string? Status, decimal? Hours, int? MechanicId);
public record AddTaskRequest(string Name, int CategoryId, int? MechanicId, string? PartCode);
public record PartRequest(int TaskId, string PartCode, int Qty);
public record TyreActionRequest(string Action, string? VehicleReg, string? TrailerReg, string? PositionCode, decimal? TreadMm, string? Reason); // fit | remove | retread | receive-retread | scrap | measure

public static class FleetEndpoints
{
    public static void MapFleet(this RouteGroupBuilder api)
    {
        var f = api.MapGroup("/fleet").WithTags("Fleet");
        f.MapGet("/vehicles", Vehicles);
        f.MapGet("/drivers", async (AppDb db) =>
        {
            var docs = await db.ComplianceDocs.Include(d => d.DocType).Where(d => d.DriverId != null).ToListAsync();
            return (await db.Drivers.Include(d => d.EmployerSupplier).Where(d => d.Active).OrderBy(d => d.Name).ToListAsync()).Select(d => new
            {
                d.Id, d.Name, Note = d.EmployerSupplier is null ? d.Notes : $"Subcontractor · {d.EmployerSupplier.Name}", d.Phone, d.LicenceNo,
                Expired = docs.Where(x => x.DriverId == d.Id).Count(FleetRules.Expired), Expiring = docs.Where(x => x.DriverId == d.Id).Count(FleetRules.ExpiringSoon)
            });
        });

        var c = api.MapGroup("/compliance").WithTags("Compliance");
        c.MapGet("/", Compliance);
        c.MapPost("/{id:int}/renew", async (AppDb db, HttpContext ctx, int id, RenewDocRequest r) =>
        {
            var actor = Actor.From(ctx); actor.Require(Roles.OpsManager, Roles.Clerk);
            var d = await db.ComplianceDocs.Include(x => x.DocType).Include(x => x.Driver).FirstOrDefaultAsync(x => x.Id == id) ?? throw new DomainException("Document not found.", 404);
            if (r.ExpiresOn <= Clock.Today) throw new DomainException("New expiry must be in the future.", 400);
            if (string.IsNullOrWhiteSpace(r.Reference)) throw new DomainException("Enter the certificate / policy reference.", 400);
            d.ExpiresOn = r.ExpiresOn; d.Reference = r.Reference.Trim();
            db.Log("Compliance", $"{d.VehicleReg ?? d.Driver!.Name}/{d.DocType.Name}", actor, $"Renewed to {r.ExpiresOn:dd MMM yyyy} · {d.Reference}");
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
        c.MapPost("/", async (AppDb db, HttpContext ctx, RecordDocRequest r) =>
        {
            var actor = Actor.From(ctx); actor.Require(Roles.OpsManager, Roles.Clerk);
            var type = await db.ComplianceDocTypes.Get(r.DocTypeId, "Document type");
            if ((type.AppliesTo == "Vehicle") != (r.VehicleReg is not null) || (r.VehicleReg is null) == (r.DriverId is null))
                throw new DomainException($"{type.Name} is recorded against a {type.AppliesTo.ToLowerInvariant()}.", 400);
            if (string.IsNullOrWhiteSpace(r.Reference)) throw new DomainException("Enter the certificate / policy reference.", 400);
            db.ComplianceDocs.Add(new ComplianceDoc { DocTypeId = type.Id, VehicleReg = r.VehicleReg, DriverId = r.DriverId, ExpiresOn = r.ExpiresOn, Reference = r.Reference.Trim() });
            db.Log("Compliance", $"{r.VehicleReg ?? r.DriverId.ToString()}/{type.Name}", actor, $"Recorded, expires {r.ExpiresOn:dd MMM yyyy}");
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
        c.MapGet("/history", async (AppDb db) => await db.Activity.Where(a => a.Entity == "Compliance").OrderByDescending(a => a.At).Take(30).ToListAsync());

        var w = api.MapGroup("/workshop").WithTags("Workshop");
        w.MapGet("/inspections", async (AppDb db) =>
        {
            // The job card holds the link to the inspection that opened it.
            var cardOf = await db.JobCards.Where(j => j.InspectionId != null).ToDictionaryAsync(j => j.InspectionId!, j => j.Id);
            return (await db.Inspections.Include(i => i.Defects).ThenInclude(d => d.InspectionItem).OrderByDescending(i => i.Id).ToListAsync())
                .Select(i => new { i.Id, Vehicle = i.VehicleReg, i.Type, i.Date, i.OdometerKm, By = i.InspectedBy, i.Status, JobCardId = cardOf.GetValueOrDefault(i.Id), Defects = i.Defects.Select(d => new { Item = d.InspectionItem!.Name, d.Note }) });
        });
        w.MapPost("/inspections", CreateInspection);
        w.MapGet("/checklist", async (AppDb db) => await db.InspectionCategories.Where(c => c.Active).OrderBy(c => c.SortOrder)
            .Select(c => new { c.Id, c.Name, Items = db.InspectionItems.Where(i => i.CategoryId == c.Id && i.Active).OrderBy(i => i.SortOrder).Select(i => new { i.Id, i.Name }).ToList() }).ToListAsync());
        w.MapGet("/job-cards", JobCards);
        w.MapPost("/job-cards/{id}/tasks", AddTask);
        w.MapPut("/job-cards/{id}/tasks/{taskId:int}", UpdateTask);
        w.MapPost("/job-cards/{id}/part-requests", RequestPart);
        w.MapPost("/part-requests/{id}/issue", IssuePart);
        w.MapPost("/job-cards/{id}/close", CloseJobCard);
        w.MapGet("/parts", async (AppDb db) => await db.Parts.Where(p => p.Active).OrderBy(p => p.Code).ToListAsync());
        w.MapGet("/mechanics", async (AppDb db) => await db.Mechanics.Where(m => m.Active).OrderBy(m => m.Name).Select(m => new { m.Id, m.Name, m.Speciality }).ToListAsync());

        var t = api.MapGroup("/tyres").WithTags("Tyre management");
        t.MapGet("/", async (AppDb db) => (await db.Tyres.Include(x => x.TyreSize).Include(x => x.Position).OrderBy(x => (x.VehicleReg ?? x.TrailerReg) == null).ThenBy(x => x.VehicleReg ?? x.TrailerReg).ThenBy(x => x.Position!.SortOrder).ThenBy(x => x.Serial).ToListAsync())
            .Select(TyreRow));
        t.MapGet("/{serial}/history", async (AppDb db, string serial) => await db.History("Tyre", serial));
        t.MapPost("/{serial}/action", TyreAction);
    }

    static object TyreRow(Tyre x) => new
    {
        x.Serial, Size = x.TyreSizeCode, Type = x.TyreSize?.Usage + (x.TyreSize?.Description is { Length: > 0 } d ? " · " + d : ""), x.Status,
        Vehicle = x.VehicleReg, Trailer = x.TrailerReg, Position = x.PositionCode, PositionName = x.Position?.Name, x.TreadMm, x.Km, x.Cost, x.Retreads
    };

    static async Task<object> Vehicles(AppDb db, AppSettings settings)
    {
        var minTread = await settings.Dec(AppSettings.TyreMinTreadMm);
        var vehicles = await db.Vehicles.Include(v => v.VehicleType).Include(v => v.DefaultDriver).Include(v => v.OwnerSupplier).Where(v => v.Active)
            .OrderBy(v => v.OwnerSupplierId != null).ThenBy(v => v.Reg).ToListAsync();
        var docs = await db.ComplianceDocs.Include(d => d.DocType).Where(d => d.VehicleReg != null).ToListAsync();
        var cards = await db.JobCards.Where(j => !j.Closed).Select(j => j.VehicleReg).ToListAsync();
        var trips = await db.ShipmentOrders.Where(s => s.DeliveredAt == null).ToListAsync();
        var tyres = await db.Tyres.Where(x => x.Status == "Fitted").ToListAsync();
        return vehicles.Select(v => new
        {
            v.Reg, v.FleetNo, Type = v.VehicleType!.Name, v.VehicleTypeCode, Category = v.VehicleType.Category, v.Status, Driver = v.DefaultDriver?.Name, v.DefaultDriverId,
            Trailer = v.DefaultTrailerReg, v.OdometerKm, v.NextServiceKm, Subcontracted = v.OwnerSupplierId != null, Owner = v.OwnerSupplier?.Name,
            Trip = trips.FirstOrDefault(s => s.TruckReg == v.Reg) is { } s ? new { s.Id, s.JobId } : null,
            OpenJobCard = cards.Contains(v.Reg),
            ExpiredDocs = docs.Where(d => d.VehicleReg == v.Reg).Count(FleetRules.Expired),
            LowTyres = tyres.Count(x => (x.VehicleReg == v.Reg || (v.DefaultTrailerReg != null && x.TrailerReg == v.DefaultTrailerReg)) && x.TreadMm < minTread)
        });
    }

    static async Task<object> Compliance(AppDb db)
    {
        var docs = await db.ComplianceDocs.Include(d => d.DocType).Include(d => d.Driver).ToListAsync();
        var rows = docs.Select(d => new
        {
            d.Id, SubjectType = d.DocType.AppliesTo, SubjectId = d.VehicleReg ?? d.Driver!.Name, d.VehicleReg, d.DriverId, DocType = d.DocType.Name, d.DocTypeId, ExpiresOn = (DateOnly?)d.ExpiresOn, d.Reference,
            DaysLeft = (int?)(d.ExpiresOn.DayNumber - Clock.Today.DayNumber),
            State = FleetRules.Expired(d) ? "Expired" : FleetRules.ExpiringSoon(d) ? "Expiring" : "Valid"
        }).ToList();
        // Applicable document types never recorded show as "Missing" so they can be captured.
        var types = await db.ComplianceDocTypes.Where(t => t.Active).ToListAsync();
        var vehicles = await db.Vehicles.Include(v => v.VehicleType).Where(v => v.Active).ToListAsync();
        var drivers = await db.Drivers.Where(d => d.Active).ToListAsync();
        var missing = vehicles.SelectMany(v => types.Where(t => t.AppliesTo == "Vehicle" && (!t.CrossBorderOnly || v.VehicleType!.CrossBorder) && !docs.Any(d => d.DocTypeId == t.Id && d.VehicleReg == v.Reg))
                .Select(t => new { Id = 0, SubjectType = "Vehicle", SubjectId = v.Reg, VehicleReg = (string?)v.Reg, DriverId = (int?)null, DocType = t.Name, DocTypeId = t.Id, ExpiresOn = (DateOnly?)null, Reference = "", DaysLeft = (int?)null, State = "Missing" }))
            .Concat(drivers.SelectMany(dr => types.Where(t => t.AppliesTo == "Driver" && !docs.Any(d => d.DocTypeId == t.Id && d.DriverId == dr.Id))
                .Select(t => new { Id = 0, SubjectType = "Driver", SubjectId = dr.Name, VehicleReg = (string?)null, DriverId = (int?)dr.Id, DocType = t.Name, DocTypeId = t.Id, ExpiresOn = (DateOnly?)null, Reference = "", DaysLeft = (int?)null, State = "Missing" })));
        return rows.Concat(missing).OrderBy(r => r.SubjectType).ThenBy(r => r.SubjectId).ThenBy(r => r.DocType);
    }

    static async Task<object> JobCards(AppDb db, AppSettings settings)
    {
        var rate = await settings.Dec(AppSettings.LabourRate);
        var cards = await db.JobCards.Include(j => j.Tasks).ThenInclude(t => t.Mechanic).Include(j => j.Tasks).ThenInclude(t => t.Category)
            .Include(j => j.Tasks).ThenInclude(t => t.PartRequests).ThenInclude(r => r.Part)
            .OrderBy(j => j.Closed).ThenByDescending(j => j.Id).AsSplitQuery().ToListAsync();
        return cards.Select(j => new
        {
            j.Id, Vehicle = j.VehicleReg, j.Source, j.InspectionId, j.OpenedOn, j.OdometerKm, j.Closed, j.ClosedAt,
            Tasks = j.Tasks.OrderBy(t => t.Id).Select(t => new { t.Id, t.Name, Category = t.Category!.Name, t.CategoryId, Mechanic = t.Mechanic?.Name ?? "", t.MechanicId, t.Status, t.Hours, t.PartCode }),
            Requests = j.Tasks.SelectMany(t => t.PartRequests).Select(r => new { r.Id, r.TaskId, r.PartCode, r.Qty, r.Status, r.RequestedBy, r.IssueNo }),
            LabourCost = j.Tasks.Sum(t => t.Hours) * rate,
            PartsCost = j.Tasks.SelectMany(t => t.PartRequests).Where(r => r.Status == "Issued").Sum(r => r.Part!.Cost * r.Qty)
        });
    }

    static async Task<IResult> CreateInspection(AppDb db, HttpContext ctx, CreateInspectionRequest r)
    {
        var actor = Actor.From(ctx); actor.Require(Roles.Workshop, Roles.Clerk);
        var veh = await db.Vehicles.Get(r.VehicleReg, "Vehicle");
        var itemIds = r.Defects.Select(d => d.InspectionItemId).ToList();
        var items = await db.InspectionItems.Include(i => i.Category).Where(i => itemIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id);
        if (items.Count != itemIds.Distinct().Count()) throw new DomainException("A defect refers to a checklist item that doesn't exist.", 400);
        var id = await db.NextNumber("INS", $"INS-{Clock.Today.Year}-", 4);
        var ins = new Inspection { Id = id, VehicleReg = veh.Reg, Type = r.Type, Date = Clock.Today, OdometerKm = r.OdometerKm, InspectedBy = actor.Name };
        ins.Defects.AddRange(r.Defects.Select(d => new InspectionDefect { InspectionId = id, InspectionItemId = d.InspectionItemId, Note = d.Note ?? "" }));
        if (veh.OdometerKm is null || r.OdometerKm > veh.OdometerKm) veh.OdometerKm = r.OdometerKm;
        string? jcId = null;

        if (ins.Defects.Count == 0) ins.Status = "Passed";
        else
        {
            // Any defect opens a job card: one task per defect, routed to the section's default mechanic, with the usual part; the truck is held.
            jcId = await db.NextNumber("JC", $"JC-{Clock.Today.Year}-", 4);
            var jc = new JobCard { Id = jcId, VehicleReg = veh.Reg, InspectionId = id, Source = $"Inspection {id}", OpenedOn = Clock.Today, OdometerKm = r.OdometerKm };
            jc.Tasks.AddRange(ins.Defects.Select(d =>
            {
                var item = items[d.InspectionItemId];
                return new JobCardTask { JobCardId = jcId, Name = item.Name + (d.Note.Length > 0 ? $" — {d.Note}" : ""), CategoryId = item.CategoryId, MechanicId = item.Category!.DefaultMechanicId, PartCode = item.DefaultPartCode };
            }));
            db.JobCards.Add(jc);
            ins.Status = "Job card opened";
            if (veh.Status == "Available") veh.Status = "In workshop";
            db.Log("JobCard", jcId, actor, $"Opened from inspection {id} · {ins.Defects.Count} defect(s)");
        }
        db.Inspections.Add(ins);
        db.Log("Inspection", id, actor, $"{r.Type} inspection · {ins.Status}");
        await db.SaveChangesAsync();
        return Results.Ok(new { ins.Id, ins.Status, JobCardId = jcId });
    }

    static async Task<JobCard> OpenCard(AppDb db, string id)
    {
        var jc = await db.JobCards.Include(j => j.Tasks).FirstOrDefaultAsync(j => j.Id == id) ?? throw new DomainException("Job card not found", 404);
        if (jc.Closed) throw new DomainException("Job card is closed.");
        return jc;
    }

    static async Task<IResult> AddTask(AppDb db, HttpContext ctx, string id, AddTaskRequest r)
    {
        var actor = Actor.From(ctx); actor.Require(Roles.Workshop);
        var jc = await OpenCard(db, id);
        if (string.IsNullOrWhiteSpace(r.Name)) throw new DomainException("Task name is required.", 400);
        var cat = await db.InspectionCategories.Get(r.CategoryId, "Category");
        jc.Tasks.Add(new JobCardTask { JobCardId = id, Name = r.Name.Trim(), CategoryId = cat.Id, MechanicId = r.MechanicId ?? cat.DefaultMechanicId, PartCode = r.PartCode });
        db.Log("JobCard", id, actor, $"Task added · {r.Name}");
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    static async Task<IResult> UpdateTask(AppDb db, HttpContext ctx, string id, int taskId, TaskUpdateRequest r)
    {
        var actor = Actor.From(ctx); actor.Require(Roles.Workshop);
        var jc = await OpenCard(db, id);
        var t = jc.Tasks.FirstOrDefault(x => x.Id == taskId) ?? throw new DomainException("Task not found", 404);
        if (r.Status is not null)
        {
            if (r.Status == "Done" && await db.SparePartRequests.AnyAsync(p => p.TaskId == taskId && p.Status == "Pending"))
                throw new DomainException("A spare part for this task is still waiting at the store.");
            t.Status = r.Status;
        }
        if (r.Hours is { } h) { if (h < 0) throw new DomainException("Hours cannot be negative.", 400); t.Hours = h; }
        if (r.MechanicId is { } m) { var mech = await db.Mechanics.Get(m, "Mechanic"); if (!mech.Active) throw new DomainException("Mechanic is inactive.", 400); t.MechanicId = m; }
        db.Log("JobCard", id, actor, $"Task {taskId} · {t.Status} · {t.Hours} h");
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    static async Task<IResult> RequestPart(AppDb db, HttpContext ctx, string id, PartRequest r)
    {
        var actor = Actor.From(ctx); actor.Require(Roles.Workshop);
        var jc = await OpenCard(db, id);
        var task = jc.Tasks.FirstOrDefault(x => x.Id == r.TaskId) ?? throw new DomainException("Task not found", 404);
        var part = await db.Parts.Get(r.PartCode, "Part");
        if (!part.Active) throw new DomainException("Part is inactive.", 400);
        if (r.Qty <= 0) throw new DomainException("Quantity must be at least 1.", 400);
        var sprId = await db.NextNumber("SPR", $"SPR-{Clock.Today.Year}-", 4);
        db.SparePartRequests.Add(new SparePartRequest { Id = sprId, TaskId = r.TaskId, PartCode = r.PartCode, Qty = r.Qty, RequestedBy = actor.Name });
        task.Status = "Awaiting parts"; task.PartCode = r.PartCode;
        db.Log("JobCard", id, actor, $"Requested {r.Qty} × {r.PartCode} ({sprId})");
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    static async Task<IResult> IssuePart(AppDb db, HttpContext ctx, string id)
    {
        var actor = Actor.From(ctx); actor.Require(Roles.Storekeeper);
        var spr = await db.SparePartRequests.Include(s => s.Task).FirstOrDefaultAsync(s => s.Id == id) ?? throw new DomainException("Spare part request not found.", 404);
        if (spr.Status != "Pending") throw new DomainException("Already handled.");
        var part = await db.Parts.Get(spr.PartCode, "Part");
        if (part.Stock < spr.Qty) throw new DomainException($"Only {part.Stock} × {part.Code} in stock; raise a purchase request.");
        part.Stock -= spr.Qty;
        spr.Status = "Issued"; spr.IssueNo = await db.NextNumber("SI", $"SI-{Clock.Today.Year}-", 4);
        if (spr.Task!.Status == "Awaiting parts") spr.Task.Status = "In progress";
        db.Log("JobCard", spr.Task.JobCardId, actor, $"Issued {spr.Qty} × {part.Code} · {spr.IssueNo}" + (part.Stock <= part.Reorder ? " · below reorder level" : ""));
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    static async Task<IResult> CloseJobCard(AppDb db, HttpContext ctx, string id)
    {
        var actor = Actor.From(ctx); actor.Require(Roles.Workshop);
        var jc = await OpenCard(db, id);
        var open = jc.Tasks.Where(t => t.Status != "Done").ToList();
        if (open.Count > 0) throw new DomainException($"Finish every task first: {string.Join(", ", open.Select(t => t.Name))}.");
        jc.Closed = true; jc.ClosedAt = DateTimeOffset.UtcNow;
        var veh = await db.Vehicles.FindAsync(jc.VehicleReg);
        if (veh is { Status: "In workshop" } && !await db.JobCards.AnyAsync(j => j.VehicleReg == jc.VehicleReg && !j.Closed && j.Id != id)) veh.Status = "Available";
        db.Log("JobCard", id, actor, "Closed · vehicle released");
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    static async Task<IResult> TyreAction(AppDb db, AppSettings settings, HttpContext ctx, string serial, TyreActionRequest r)
    {
        var actor = Actor.From(ctx); actor.Require(Roles.Workshop);
        var t = await db.Tyres.Include(x => x.TyreSize).Include(x => x.Position).FirstOrDefaultAsync(x => x.Serial == serial) ?? throw new DomainException("Tyre not found.", 404);
        var minTread = await settings.Dec(AppSettings.TyreMinTreadMm);
        string text;
        switch (r.Action)
        {
            case "fit":
            {
                if (!t.Status.StartsWith("In store")) throw new DomainException("Only a tyre in store can be fitted.");
                var pos = r.PositionCode is null ? null : await db.TyrePositions.FindAsync(r.PositionCode);
                if (pos is null) throw new DomainException("Pick a wheel position.", 400);
                var onTrailer = pos.AppliesTo == "Trailer";
                var holder = onTrailer ? r.TrailerReg : r.VehicleReg;
                if (string.IsNullOrEmpty(holder)) throw new DomainException(onTrailer ? "Pick the trailer." : "Pick the vehicle.", 400);
                if (pos.TyreSizeCode != t.TyreSizeCode) throw new DomainException($"{pos.Name} takes {pos.TyreSizeCode}; this tyre is {t.TyreSizeCode}.");
                if (await db.Tyres.AnyAsync(x => x.PositionCode == pos.Code && x.Status == "Fitted" && (onTrailer ? x.TrailerReg == holder : x.VehicleReg == holder)))
                    throw new DomainException($"{holder} {pos.Code} already has a tyre; remove it first.");
                t.Status = "Fitted"; t.PositionCode = pos.Code; t.VehicleReg = onTrailer ? null : holder; t.TrailerReg = onTrailer ? holder : null;
                text = $"Fitted to {holder} {pos.Code}";
                break;
            }
            case "remove":
                if (t.Status != "Fitted") throw new DomainException("Tyre is not fitted.");
                text = $"Removed from {t.VehicleReg ?? t.TrailerReg} {t.PositionCode} at {t.TreadMm} mm" + (r.Reason is { Length: > 0 } ? $" — {r.Reason}" : "");
                t.Status = t.TreadMm < minTread ? "Awaiting retread" : "In store · used"; t.VehicleReg = null; t.TrailerReg = null; t.PositionCode = null;
                break;
            case "retread":
                if (t.Status is not ("Awaiting retread" or "In store · used")) throw new DomainException("Only a removed tyre can go to the retreader.");
                var max = await settings.Int(AppSettings.MaxRetreads);
                if (t.Retreads >= max) throw new DomainException($"Casing already retreaded {max} times; scrap it.");
                t.Status = "At retreader"; text = "Sent to retreader";
                break;
            case "receive-retread":
                if (t.Status != "At retreader") throw new DomainException("Tyre is not at the retreader.");
                var cost = await settings.Dec(AppSettings.RetreadCost);
                t.Status = "In store · retreaded"; t.Retreads++; t.TreadMm = await settings.Dec(AppSettings.RetreadTreadMm); t.Cost += cost; text = $"Received retreaded · cost ${cost:N0}";
                break;
            case "scrap":
                if (t.Status == "Fitted") throw new DomainException("Remove the tyre before scrapping it.");
                t.Status = "Scrapped"; text = "Scrapped" + (r.Reason is { Length: > 0 } ? $" · {r.Reason}" : "");
                break;
            case "measure":
                if (r.TreadMm is not { } mm || mm < 0 || mm > 25) throw new DomainException("Enter tread depth in mm.", 400);
                t.TreadMm = mm; text = $"Tread measured {mm} mm" + (mm < minTread ? " · below legal minimum" : "");
                break;
            default: throw new DomainException("Unknown tyre action.", 400);
        }
        db.Log("Tyre", serial, actor, text);
        await db.SaveChangesAsync();
        return Results.Ok(TyreRow(t));
    }
}
