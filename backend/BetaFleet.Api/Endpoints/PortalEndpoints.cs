using BetaFleet.Api.Data;
using BetaFleet.Api.Domain;
using BetaFleet.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BetaFleet.Api.Endpoints;

public record TransportRequestInput(int CustomerId, string[] Units, string Cargo, string? Weight, string From, string To, DateOnly Date, string? Reference, string? Notes);

public static class PortalEndpoints
{
    public static void MapPortal(this RouteGroupBuilder api)
    {
        api.MapGet("/customers", async (AppDb db) => await db.Customers.Where(c => c.Active).OrderBy(c => c.Name).ToListAsync()).WithTags("Lookups");
        // Every dropdown in the app comes from here, i.e. from active master data.
        api.MapGet("/lookups", async (AppDb db) => new
        {
            Units = await db.BusinessUnits.Where(u => u.Active).OrderBy(u => u.SortOrder).Select(u => new { u.Code, u.Name, u.ShortName, u.Color, u.IsOperational, u.StageName }).ToListAsync(),
            Customers = await db.Customers.Where(c => c.Active).OrderBy(c => c.Name).Select(c => new { c.Id, c.Name }).ToListAsync(),
            Suppliers = await db.Suppliers.Where(s => s.Active).OrderBy(s => s.Name).Select(s => new { s.Id, s.Name, s.Category }).ToListAsync(),
            Currencies = await db.Currencies.Where(c => c.Active).OrderBy(c => c.Code != "USD").ThenBy(c => c.Code).Select(c => new { c.Code, c.Name }).ToListAsync(),
            Routes = await db.Routes.Where(r => r.Active).OrderBy(r => r.Code).Select(r => new { r.Code, r.Name }).ToListAsync(),
            Vehicles = await db.Vehicles.Where(v => v.Active).OrderBy(v => v.Reg).Select(v => new { v.Reg, Type = v.VehicleType!.Name, v.VehicleType.Category, v.Status, Subcontracted = v.OwnerSupplierId != null, v.DefaultDriverId, v.DefaultTrailerReg }).ToListAsync(),
            Drivers = await db.Drivers.Where(d => d.Active).OrderBy(d => d.Name).Select(d => new { d.Id, d.Name }).ToListAsync(),
            Trailers = await db.Trailers.Where(t => t.Active).OrderBy(t => t.Reg).Select(t => t.Reg).ToListAsync(),
            Warehouses = await db.Locations.Where(l => l.Active && l.Type == "Warehouse").OrderBy(l => l.Name).Select(l => new { l.Id, l.Name }).ToListAsync(),
            Depots = await db.Locations.Where(l => l.Active && l.Type == "Empty depot").OrderBy(l => l.Name).Select(l => new { l.Id, l.Name }).ToListAsync(),
            EntryTypes = await db.EntryTypes.Where(e => e.Active).OrderBy(e => e.Name).Select(e => new { e.Code, e.Name }).ToListAsync(),
            ContainerTypes = await db.ContainerTypes.Where(c => c.Active).OrderBy(c => c.LengthFt).ThenBy(c => c.Name).Select(c => new { c.Code, c.Name }).ToListAsync(),
            ExpenseTypes = await db.ExpenseTypes.Where(e => e.Active).OrderBy(e => e.Name).Select(e => new { e.Id, Unit = e.UnitCode, e.Name, e.DefaultRechargeable }).ToListAsync(),
            ChargeTypes = await db.ChargeTypes.Where(c => c.Active).OrderBy(c => c.Name).Select(c => new { c.Id, c.Code, c.Name, Unit = c.UnitCode, c.IsDisbursement, c.DefaultRate, c.Basis }).ToListAsync(),
            ClearingStages = ClearingEntry.Stages,
            RequestSteps = TransportRequest.Steps
        }).WithTags("Lookups");

        var p = api.MapGroup("/portal").WithTags("Customer portal");
        p.MapGet("/{customerId:int}", Overview);
        p.MapPost("/requests", Submit);
        p.MapGet("/requests", async (AppDb db) => (await db.TransportRequests.Include(r => r.Customer).Include(r => r.Units).OrderByDescending(r => r.Id).ToListAsync())
            .Select(r => new { r.Id, Customer = r.Customer.Name, r.CustomerId, Services = string.Concat(r.Units.Select(u => u.UnitCode)), r.Cargo, r.Weight, From = r.FromText, To = r.ToText, r.Date, r.Reference, r.Notes, r.Step, r.JobId }));
        p.MapPost("/requests/{id}/review", Review);
        p.MapPost("/requests/{id}/open-job", OpenJob);
    }

    static async Task<IResult> Overview(AppDb db, AppSettings settings, int customerId)
    {
        var customer = await db.Customers.Get(customerId, "Customer");
        var units = await JobRules.UnitMap(db);
        var jobs = await db.Jobs.Include(j => j.Timeline).Include(j => j.Legs).Include(j => j.Documents).ThenInclude(d => d.DocumentType)
            .Where(j => j.CustomerId == customerId).OrderByDescending(j => j.Id).AsSplitQuery().ToListAsync();
        var ids = jobs.Select(j => j.Id).ToList();
        var trips = await db.ShipmentOrders.Where(s => ids.Contains(s.JobId)).ToListAsync();
        var invoices = await db.Invoices.Include(i => i.Lines).Where(i => i.CustomerId == customerId).OrderByDescending(i => i.No).ToListAsync();
        var requests = await db.TransportRequests.Include(r => r.Units).Where(r => r.CustomerId == customerId).OrderByDescending(r => r.Id).ToListAsync();
        var containers = await db.Containers.Include(c => c.Events).Include(c => c.ContainerType).Include(c => c.Depot).Where(c => ids.Contains(c.JobId)).ToListAsync();
        var free = await settings.Int(AppSettings.ContainerFreeDays);
        return Results.Ok(new
        {
            Customer = new { customer.Id, customer.Name, customer.CreditLimit, customer.OpenBalance },
            Jobs = jobs.Select(j => new
            {
                j.Id, j.Reference, j.Cargo, j.Stage, j.ProgressPct, Eta = JobEndpoints.FmtEta(j.EtaDate), Units = j.Legs.OrderBy(l => units[l.UnitCode].SortOrder).Select(l => l.UnitCode),
                // Customers see milestones and the documents marked customer-visible, never internal costs.
                Milestones = j.Timeline.OrderBy(t => t.Done ? 0 : 1).ThenBy(t => t.Date).Select(t => new { t.Date, Unit = t.UnitCode, t.Title, t.Done }),
                Documents = j.Documents.Where(d => d.DocumentType.CustomerVisible && d.Status is "Received" or "Released" or "Signed" or "Generated")
                    .Select(d => new { d.DocumentType.Name, d.Reference, d.Status }),
                Trips = trips.Where(s => s.JobId == j.Id).Select(s => new { s.Id, Truck = s.TruckReg, s.Place, s.ProgressPct, s.Eta, s.Status, s.DeliveredAt }),
                Containers = containers.Where(c => c.JobId == j.Id).Select(c => ClearingEndpoints.ContainerRow(c, free))
            }),
            Invoices = invoices.Select(i => { var t = FinanceEndpoints.Totals(i); return new { i.No, i.Date, Sbu = i.SbuCode ?? "ALL", i.Status, Jobs = i.Lines.Select(l => l.JobId).Distinct(), t.Total }; }),
            Requests = requests.Select(r => new { r.Id, Services = string.Concat(r.Units.Select(u => u.UnitCode)), r.Cargo, From = r.FromText, To = r.ToText, r.Date, r.Step, r.JobId }),
            Steps = TransportRequest.Steps
        });
    }

    static async Task<IResult> Submit(AppDb db, HttpContext ctx, TransportRequestInput r)
    {
        var actor = Actor.From(ctx);
        // A customer account can only request for its own company, whatever the body says.
        var customerId = actor.Role == Roles.Customer ? actor.CustomerId!.Value : r.CustomerId;
        var customer = await db.Customers.Get(customerId, "Customer");
        var valid = await db.BusinessUnits.Where(u => u.IsOperational && u.Active).Select(u => u.Code).ToListAsync();
        var units = r.Units.Distinct().Where(valid.Contains).ToArray();
        if (units.Length == 0) throw new DomainException("Pick at least one service.", 400);
        if (string.IsNullOrWhiteSpace(r.Cargo) || string.IsNullOrWhiteSpace(r.From) || string.IsNullOrWhiteSpace(r.To)) throw new DomainException("Cargo, from and to are required.", 400);
        if (r.Date < Clock.Today) throw new DomainException("Pick-up date cannot be in the past.", 400);
        var id = await db.NextNumber("PR", $"PR-{Clock.Today.Year}-", 4);
        var req = new TransportRequest
        {
            Id = id, CustomerId = customer.Id, Cargo = r.Cargo.Trim(), Weight = r.Weight ?? "", FromText = r.From.Trim(), ToText = r.To.Trim(),
            Date = r.Date, Reference = r.Reference ?? "", Notes = r.Notes ?? ""
        };
        req.Units.AddRange(units.Select(u => new TransportRequestUnit { RequestId = id, UnitCode = u }));
        db.TransportRequests.Add(req);
        db.Log("TransportRequest", id, actor, $"Submitted by {customer.Name}");
        await db.SaveChangesAsync();
        return Results.Created($"/api/portal/requests/{id}", new { id });
    }

    static async Task<IResult> Review(AppDb db, HttpContext ctx, string id)
    {
        var actor = Actor.From(ctx); actor.Require(Roles.OpsManager, Roles.Clerk);
        var r = await db.TransportRequests.Get(id, "Request");
        if (r.Step >= 2) throw new DomainException("Already approved.");
        r.Step++;
        db.Log("TransportRequest", id, actor, TransportRequest.Steps[r.Step]);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    static async Task<IResult> OpenJob(AppDb db, HttpContext ctx, string id)
    {
        var actor = Actor.From(ctx); actor.Require(Roles.OpsManager, Roles.Clerk);
        var r = await db.TransportRequests.Include(x => x.Customer).Include(x => x.Units).FirstOrDefaultAsync(x => x.Id == id) ?? throw new DomainException("Request not found", 404);
        if (r.Step != 2) throw new DomainException("Approve the request before opening a job file.");
        var codes = r.Units.Select(u => u.UnitCode).ToList();
        var jobId = await db.NextNumber("JOB", $"JOB-{Clock.Today.Year}-", 5);
        var job = new Job
        {
            Id = jobId, CustomerId = r.CustomerId, Reference = r.Reference.Length > 0 ? r.Reference : r.Id, Cargo = r.Cargo, OwnerName = actor.Name,
            OpenedOn = Clock.Today, EtaDate = r.Date, Direction = codes.Contains(Units.Clearing) ? "Import" : "Local"
        };
        db.Jobs.Add(job);
        await JobEndpoints.AddLegs(db, job, codes, $"New file from portal request {r.Id} · {r.Cargo} · {r.FromText} → {r.ToText}", codes.Contains(Units.Transit) ? "T1" : "HC", null, 1, null, 1);
        db.AddTimeline(jobId, Units.File, $"File opened from portal request {r.Id}", $"{r.Customer.Name} · {r.Cargo}");
        r.Step = 3; r.JobId = jobId;
        db.Log("TransportRequest", id, actor, $"Job file {jobId} opened");
        await db.SaveChangesAsync();
        return Results.Ok(new { jobId });
    }
}
