using BetaFleet.Api.Data;
using BetaFleet.Api.Domain;
using BetaFleet.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BetaFleet.Api.Endpoints;

public record CreateJobRequest(
    int CustomerId, string Direction, string Reference, string Cargo, string CargoType, string? Quotation, DateOnly? Eta,
    string[] Units, string? EntryTypeCode, int? WarehouseId, int? Drops, string? RouteCode, int? Trucks);

public record UpdateLegRequest(string Status, int ProgressPct, string? Summary);

public static class JobEndpoints
{
    public static void MapJobs(this RouteGroupBuilder api)
    {
        api.MapGet("/dashboard", Dashboard);

        var jobs = api.MapGroup("/jobs").WithTags("Job files");
        jobs.MapGet("/", async (AppDb db, string? unit, string? q) =>
        {
            var query = db.Jobs.Include(j => j.Customer).Include(j => j.Legs).AsQueryable();
            if (!string.IsNullOrEmpty(unit)) query = query.Where(j => j.Legs.Any(l => l.UnitCode == unit));
            if (!string.IsNullOrWhiteSpace(q))
            {
                var s = $"%{q.Trim()}%";
                query = query.Where(j => EF.Functions.ILike(j.Id + " " + j.Customer.Name + " " + j.Reference + " " + j.Cargo, s));
            }
            var units = await JobRules.UnitMap(db);
            return (await query.OrderByDescending(j => j.Id).AsSplitQuery().ToListAsync()).Select(j => JobRow(j, units));
        });
        jobs.MapGet("/{id}", JobDetail);
        jobs.MapPost("/", CreateJob);
        jobs.MapPost("/{id}/units/{unit}", AddUnit);
        jobs.MapPut("/{id}/legs/{unit}", UpdateLeg);

        var ho = api.MapGroup("/handoffs").WithTags("Hand-over queue");
        ho.MapGet("/", async (AppDb db, string? unit) =>
            await db.Handoffs.Where(h => unit == null || h.UnitCode == unit).OrderBy(h => h.State == "Waiting" ? 0 : 1).ThenByDescending(h => h.CreatedAt).Select(h => HandoffRow(h)).ToListAsync());
        ho.MapPost("/{id:int}/accept", AcceptHandoff);
    }

    public static string FmtEta(DateOnly? d) => d?.ToString("dd MMM") ?? "—";

    public static object JobRow(Job j, IReadOnlyDictionary<string, BusinessUnit> units) => new
    {
        j.Id, Customer = j.Customer.Name, j.CustomerId, j.Reference, j.Cargo, j.CargoType, j.Direction,
        Units = j.Legs.OrderBy(l => units[l.UnitCode].SortOrder).Select(l => l.UnitCode),
        j.Stage, j.ProgressPct, Owner = j.OwnerName, j.OpenedOn, Eta = FmtEta(j.EtaDate), j.EtaDate, j.Alert
    };

    public static object HandoffRow(Handoff h) => new { h.Id, Unit = h.UnitCode, FromUnit = h.FromUnitCode, h.JobId, h.Title, h.Note, h.State, h.AcceptedBy, h.CreatedAt, h.AcceptedAt };

    static async Task<object> Dashboard(AppDb db)
    {
        var units = await JobRules.UnitMap(db);
        var jobs = await db.Jobs.Include(j => j.Customer).Include(j => j.Legs).AsSplitQuery().ToListAsync();
        var open = jobs.Where(j => j.Stage != "Closed").ToList();
        var docs = await db.ComplianceDocs.Include(d => d.DocType).ToListAsync();
        var ready = await db.Charges.Where(c => c.Status == "Ready" && c.InvoiceNo == null).SumAsync(c => c.Kind == ChargeKind.Disbursement ? c.Cost : c.Revenue);
        var stageNames = units.Values.Where(u => u.IsOperational).OrderBy(u => u.SortOrder).Select(u => u.StageName!).Append("Billing");
        return new
        {
            Stages = stageNames.Select(s => new { Stage = s, Count = jobs.Count(j => j.Stage == s) }),
            OpenJobs = open.Count,
            Exceptions = jobs.Where(j => j.Alert != "").Select(j => new { j.Id, Customer = j.Customer.Name, j.Alert }),
            HandoffsWaiting = await db.Handoffs.CountAsync(h => h.State == "Waiting"),
            ReadyToInvoice = ready,
            FmPending = await db.FillingMasters.CountAsync(f => f.Status == FmStatus.Pending),
            FmApproved = await db.FillingMasters.CountAsync(f => f.Status == FmStatus.Approved || f.Status == FmStatus.Disbursed),
            ExpiredDocs = docs.Count(FleetRules.Expired),
            ExpensesPending = await db.Expenses.CountAsync(e => e.Status == ExpStatus.PendingHead || e.Status == ExpStatus.PendingFinance),
            ExpensesToPay = await db.Expenses.CountAsync(e => e.Status == ExpStatus.Approved),
            OpenJobCards = await db.JobCards.CountAsync(j => !j.Closed),
            ActiveJobs = open.OrderByDescending(j => j.Id).Take(6).Select(j => JobRow(j, units)),
            Alerts = await db.TrackingAlerts.OrderByDescending(a => a.At).Take(4)
                .Select(a => new { a.Id, a.Severity, a.Kind, a.Text, a.ShipmentOrderId, a.ShipmentOrder!.JobId, a.At }).ToListAsync(),
            Handoffs = await db.Handoffs.Where(h => h.State == "Waiting").OrderByDescending(h => h.CreatedAt).Take(5).Select(h => HandoffRow(h)).ToListAsync()
        };
    }

    static async Task<IResult> JobDetail(AppDb db, string id)
    {
        var j = await db.Jobs.Include(x => x.Customer).Include(x => x.Legs).ThenInclude(l => l.Location).Include(x => x.Documents).ThenInclude(d => d.DocumentType)
            .Include(x => x.Charges).Include(x => x.Timeline).AsSplitQuery().FirstOrDefaultAsync(x => x.Id == id);
        if (j is null) return Results.NotFound();
        var units = await JobRules.UnitMap(db);
        var expenses = await db.Expenses.Include(e => e.ExpenseType).Include(e => e.Supplier).Where(e => e.JobId == id).OrderByDescending(e => e.Date).ToListAsync();
        var revenue = j.Charges.Where(c => c.Kind == ChargeKind.Revenue).Sum(c => c.Revenue);
        var cost = j.Charges.Where(c => c.Kind == ChargeKind.Revenue).Sum(c => c.Cost)
                   + expenses.Where(e => !e.Rechargeable && e.Status is ExpStatus.Approved or ExpStatus.Paid).Sum(e => e.Amount);
        var freeDays = await new AppSettings(db).Int(AppSettings.ContainerFreeDays);
        return Results.Ok(new
        {
            Job = JobRow(j, units),
            Legs = units.Values.Where(u => u.IsOperational).OrderBy(u => u.SortOrder).Select(u => j.Legs.FirstOrDefault(l => l.UnitCode == u.Code) is { } l
                ? (object)new { Unit = l.UnitCode, l.Number, l.Status, l.ProgressPct, Owner = l.OwnerName, l.Summary, Location = l.Location?.Name }
                : new { Unit = u.Code, Off = true }),
            Timeline = j.Timeline.OrderBy(t => t.Done ? 0 : 1).ThenBy(t => t.Date).ThenBy(t => t.Id).Select(t => new { t.Id, t.Date, Unit = t.UnitCode, t.Title, t.Detail, t.Done }),
            Documents = j.Documents.OrderBy(d => units[d.DocumentType.UnitCode].SortOrder).Select(d => new { d.Id, Unit = d.DocumentType.UnitCode, Name = d.DocumentType.Name, d.Reference, d.Status }),
            Charges = j.Charges.OrderBy(c => units[c.UnitCode].SortOrder).Select(c => new { c.Id, Unit = c.UnitCode, c.Description, c.Kind, c.Revenue, c.Cost, c.Status, c.InvoiceNo }),
            Expenses = expenses.Select(FinanceEndpoints.ExpenseRow),
            Clearing = await db.ClearingEntries.Where(c => c.JobId == id).Select(c => new { c.Id, EntryNo = c.EntryNo ?? "Not yet lodged", EntryType = c.EntryType!.Name, c.Stage, c.Containers }).ToListAsync(),
            Containers = (await db.Containers.Include(c => c.ContainerType).Include(c => c.Depot).Include(c => c.Events).Where(c => c.JobId == id).OrderBy(c => c.Number).ToListAsync())
                .Select(c => ClearingEndpoints.ContainerRow(c, freeDays)),
            Shipments = (await TransitEndpoints.ShipmentQuery(db).Where(s => s.JobId == id).ToListAsync()).Select(TransitEndpoints.ShipmentRow),
            Handoffs = await db.Handoffs.Where(h => h.JobId == id).OrderByDescending(h => h.CreatedAt).Select(h => HandoffRow(h)).ToListAsync(),
            Profit = new { Revenue = revenue, Cost = cost, Margin = revenue - cost, MarginPct = revenue == 0 ? 0 : Math.Round((revenue - cost) / revenue * 100, 1) }
        });
    }

    /// Adds a leg for each unit, the hand-over that tells the unit, and a clearing entry for a C leg. Used by the wizard and by portal requests.
    public static async Task AddLegs(AppDb db, Job job, IEnumerable<string> unitCodes, string note, string? entryType, string? routeName, int trucks, int? warehouseId, int drops, string? nextAfterClearing = null)
    {
        var units = await JobRules.UnitMap(db);
        var codes = unitCodes.Where(c => units.TryGetValue(c, out var u) && u.IsOperational && u.Active).OrderBy(c => units[c].SortOrder).ToList();
        if (codes.Count == 0) throw new DomainException("Tick at least one business unit.", 400);
        foreach (var code in codes)
        {
            var u = units[code];
            var legNo = await JobRules.NextLegNumber(db, u);
            var wh = code == Units.Warehousing ? warehouseId : null;
            var title = code switch
            {
                Units.Clearing => $"Lodge {(entryType is null ? "customs" : (await db.EntryTypes.FindAsync(entryType))?.Name)} entry",
                Units.Warehousing => wh is null ? "Inbound advice" : $"Inbound advice to {(await db.Locations.FindAsync(wh))?.Name}",
                Units.Distribution => $"Plan {drops} delivery point(s)",
                _ => $"Truck request · {trucks} truck(s){(routeName is null ? "" : " · " + routeName)}"
            };
            job.Legs.Add(new JobLeg { JobId = job.Id, UnitCode = code, Number = legNo, Status = "Hand-over sent", Summary = title, LocationId = wh });
            db.Handoffs.Add(new Handoff { UnitCode = code, JobId = job.Id, FromUnitCode = Units.File, CreatedAt = DateTimeOffset.UtcNow, Title = title, Note = note });
            if (code == Units.Clearing)
            {
                // Released cargo goes to the warehouse if there is one, else straight onto trucks, else to local delivery; none = customer collects.
                var next = nextAfterClearing ?? new[] { Units.Warehousing, Units.Transit, Units.Distribution }.FirstOrDefault(codes.Contains);
                db.ClearingEntries.Add(new ClearingEntry { Id = legNo, JobId = job.Id, EntryTypeCode = entryType ?? "HC", Containers = job.Cargo, NextUnitCode = next });
            }
        }
    }

    static async Task<IResult> CreateJob(AppDb db, HttpContext ctx, CreateJobRequest r)
    {
        var actor = Actor.From(ctx);
        actor.Require(Roles.Clerk, Roles.OpsManager);
        if (string.IsNullOrWhiteSpace(r.Reference) || string.IsNullOrWhiteSpace(r.Cargo)) throw new DomainException("Reference and cargo are required.", 400);
        var customer = await db.Customers.Get(r.CustomerId, "Customer");
        if (!customer.Active) throw new DomainException($"{customer.Name} is inactive.", 400);
        if (r.EntryTypeCode is not null && await db.EntryTypes.FindAsync(r.EntryTypeCode) is null) throw new DomainException("Unknown customs entry type.", 400);
        var route = r.RouteCode is null ? null : await db.Routes.FindAsync(r.RouteCode);

        var id = await db.NextNumber("JOB", $"JOB-{Clock.Today.Year}-", 5);
        var job = new Job
        {
            Id = id, CustomerId = customer.Id, Reference = r.Reference.Trim(), Cargo = r.Cargo.Trim(), CargoType = r.CargoType, Direction = r.Direction,
            OwnerName = actor.Name, OpenedOn = Clock.Today, EtaDate = r.Eta, Quotation = string.IsNullOrWhiteSpace(r.Quotation) ? null : r.Quotation.Trim()
        };
        db.Jobs.Add(job);
        await AddLegs(db, job, r.Units, $"New file {id} · {customer.Name}" + (job.Quotation is { } q ? $" · from {q}" : ""), r.EntryTypeCode, route?.Name, r.Trucks ?? 1, r.WarehouseId, r.Drops ?? 1);
        db.AddTimeline(id, Units.File, "File opened" + (job.Quotation is { } qq ? $" from quotation {qq}" : ""), $"{customer.Name} · {r.Cargo} · units {string.Join(", ", job.Legs.Select(l => l.UnitCode))}");
        db.Log("Job", id, actor, "Job file opened");
        await db.SaveChangesAsync();
        return Results.Created($"/api/jobs/{id}", new { id });
    }

    static async Task<IResult> AddUnit(AppDb db, HttpContext ctx, string id, string unit)
    {
        var actor = Actor.From(ctx);
        actor.Require(Roles.Clerk, Roles.OpsManager);
        var job = await JobRules.LoadForUpdate(db, id);
        if (job.Legs.Any(l => l.UnitCode == unit)) throw new DomainException("This unit is already on the file.");
        if (job.Stage == "Closed") throw new DomainException("A closed file cannot take new units.");
        await AddLegs(db, job, [unit], $"Added by {actor.Name}", null, null, 1, null, 1);
        var u = (await JobRules.UnitMap(db))[unit];
        db.AddTimeline(id, unit, $"{u.Name} added to file", $"Hand-over sent · {actor.Name}");
        await JobRules.RecomputeAsync(db, job);
        db.Log("Job", id, actor, $"Added unit {unit}");
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    static async Task<IResult> UpdateLeg(AppDb db, HttpContext ctx, string id, string unit, UpdateLegRequest r)
    {
        var actor = Actor.From(ctx);
        actor.Require(Roles.Clerk, Roles.OpsManager, Roles.UnitHead);
        var job = await JobRules.LoadForUpdate(db, id);
        var leg = job.Legs.FirstOrDefault(l => l.UnitCode == unit) ?? throw new DomainException("This unit is not on the file.", 404);
        leg.Status = r.Status; leg.ProgressPct = Math.Clamp(r.ProgressPct, 0, 100);
        if (r.Summary is not null) leg.Summary = r.Summary;
        if (leg.ProgressPct == 100) db.AddTimeline(id, unit, "Leg completed", leg.Summary);
        await JobRules.RecomputeAsync(db, job);
        db.Log("Job", id, actor, $"Leg {unit} → {r.Status} ({leg.ProgressPct}%)");
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    static async Task<IResult> AcceptHandoff(AppDb db, HttpContext ctx, int id)
    {
        var actor = Actor.From(ctx);
        var h = await db.Handoffs.Get(id, "Hand-over");
        if (h.State != "Waiting") throw new DomainException("This hand-over has already been accepted.");
        h.State = "Accepted"; h.AcceptedBy = actor.Name; h.AcceptedAt = DateTimeOffset.UtcNow;
        var job = await JobRules.LoadForUpdate(db, h.JobId);
        var leg = job.Legs.FirstOrDefault(l => l.UnitCode == h.UnitCode);
        if (leg is not null && leg.ProgressPct == 0) { leg.Status = "In progress"; leg.ProgressPct = 10; leg.OwnerName = actor.Name; }
        var unitName = (await db.BusinessUnits.FindAsync(h.UnitCode))?.Name ?? h.UnitCode;
        db.AddTimeline(h.JobId, h.UnitCode, $"Hand-over accepted by {unitName}", $"{h.Title} · {actor.Name}");
        await JobRules.RecomputeAsync(db, job);
        db.Log("Handoff", id.ToString(), actor, "Accepted");
        await db.SaveChangesAsync();
        return Results.Ok(HandoffRow(h));
    }
}
