using BetaFleet.Api.Data;
using BetaFleet.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BetaFleet.Api.Domain;

public static class RouteRules
{
    public static decimal VariancePct(decimal standard, decimal requested) =>
        standard == 0 ? (requested == 0 ? 0 : 100) : Math.Round((requested - standard) / standard * 100, 1);

    /// The route's standard trip budget, as configured in Route cost lines.
    public static Task<List<RouteCostLine>> Lines(AppDb db, string routeCode) =>
        db.RouteCostLines.Include(l => l.CostItem).Where(l => l.RouteCode == routeCode).OrderBy(l => l.CostItem!.SortOrder).ToListAsync();
}

public record FitCheck(string Key, string Label, bool Ok, string Detail);

public static class FleetRules
{
    public static bool Expired(ComplianceDoc d) => d.ExpiresOn < Clock.Today;
    public static bool ExpiringSoon(ComplianceDoc d) => d.ExpiresOn >= Clock.Today && d.ExpiresOn <= Clock.Today.AddDays(d.DocType?.ReminderDays ?? 30);

    /// Is this truck + trailer + driver allowed on the road? Used before submitting, approving and dispatching a trip.
    public static async Task<List<FitCheck>> FitChecks(AppDb db, AppSettings settings, string? truck, string? trailer, int? driverId)
    {
        var checks = new List<FitCheck>();
        if (string.IsNullOrEmpty(truck) || driverId is null)
        {
            checks.Add(new("assign", "Truck and driver assigned", false, "Assign a truck, trailer and driver first"));
            return checks;
        }
        var veh = await db.Vehicles.Include(v => v.VehicleType).FirstOrDefaultAsync(v => v.Reg == truck);
        if (veh is null || !veh.Active) { checks.Add(new("veh", "Vehicle on fleet register", false, $"{truck} is not an active fleet vehicle")); return checks; }
        var driver = await db.Drivers.FindAsync(driverId);
        if (driver is null || !driver.Active) { checks.Add(new("drv", "Driver on register", false, "Driver is not active")); return checks; }

        var openCards = await db.JobCards.CountAsync(j => j.VehicleReg == truck && !j.Closed);
        checks.Add(new("jc", "No open job cards", openCards == 0, openCards == 0 ? "Workshop clear" : $"{openCards} open job card(s)"));

        if (veh.OwnerSupplierId is null && veh.OdometerKm is { } odo && veh.NextServiceKm is { } svc)
            checks.Add(new("svc", "Service not overdue", odo < svc, $"Odometer {odo:N0} km · next service {svc:N0} km"));

        var minTread = await settings.Dec(AppSettings.TyreMinTreadMm);
        var tyres = await db.Tyres.Where(t => t.Status == "Fitted" && (t.VehicleReg == truck || (trailer != null && t.TrailerReg == trailer))).ToListAsync();
        if (tyres.Count > 0)
        {
            var low = tyres.MinBy(t => t.TreadMm)!;
            checks.Add(new("tyre", "Tyres above minimum tread", low.TreadMm >= minTread, $"Lowest tread {low.TreadMm} mm at {low.VehicleReg ?? low.TrailerReg} {low.PositionCode} (minimum {minTread} mm)"));
        }

        var docs = await db.ComplianceDocs.Include(d => d.DocType).Include(d => d.Driver)
            .Where(d => d.VehicleReg == truck || d.DriverId == driverId).ToListAsync();
        var expired = docs.Where(Expired).ToList();
        // A document type that applies but has never been recorded counts as missing.
        var requiredTypes = await db.ComplianceDocTypes.Where(t => t.Active && (t.AppliesTo == "Driver" || !t.CrossBorderOnly || veh.VehicleType!.CrossBorder)).ToListAsync();
        var missing = requiredTypes.Where(t => !docs.Any(d => d.DocTypeId == t.Id && (t.AppliesTo == "Vehicle" ? d.VehicleReg == truck : d.DriverId == driverId))).ToList();
        var problems = expired.Select(d => $"{d.VehicleReg ?? d.Driver!.Name} {d.DocType.Name} expired").Concat(missing.Select(t => $"{(t.AppliesTo == "Vehicle" ? truck : driver.Name)} {t.Name} not recorded")).ToList();
        checks.Add(new("docs", "Truck and driver documents valid", problems.Count == 0,
            problems.Count == 0 ? "All licences, insurance and permits valid" : string.Join("; ", problems)));
        return checks;
    }

    public static async Task EnsureFit(AppDb db, AppSettings s, string? truck, string? trailer, int? driverId)
    {
        var failed = (await FitChecks(db, s, truck, trailer, driverId)).Where(c => !c.Ok).ToList();
        if (failed.Count > 0) throw new DomainException("Truck is not fit for the trip: " + string.Join("; ", failed.Select(f => f.Detail)));
    }
}

public static class JobRules
{
    /// Stage and progress follow the legs: the first unfinished unit (in unit sort order) is where the file sits.
    public static void Recompute(Job job, IReadOnlyDictionary<string, BusinessUnit> units)
    {
        if (job.Legs.Count == 0) return;
        job.ProgressPct = (int)Math.Round(job.Legs.Average(l => l.ProgressPct));
        var open = job.Legs.Where(l => l.ProgressPct < 100).OrderBy(l => units[l.UnitCode].SortOrder).FirstOrDefault();
        if (open is not null)
        {
            job.Stage = job.Legs.All(l => l.ProgressPct == 0) ? "Opened" : units[open.UnitCode].StageName ?? units[open.UnitCode].Name;
            return;
        }
        // Work is done: the file stays in Billing until it has charges and every billable one is invoiced.
        var billable = job.Charges.Where(c => c.Revenue > 0 || c.Kind == ChargeKind.Disbursement).ToList();
        job.Stage = billable.Count == 0 || billable.Any(c => c.Status != "Billed") ? "Billing" : "Closed";
        if (job.Stage == "Closed") job.ProgressPct = 100;
    }

    public static Task<Dictionary<string, BusinessUnit>> UnitMap(AppDb db) => db.BusinessUnits.AsNoTracking().ToDictionaryAsync(u => u.Code);

    /// Loads a job with what Recompute needs.
    public static async Task<Job> LoadForUpdate(AppDb db, string id) =>
        await db.Jobs.Include(j => j.Legs).Include(j => j.Charges).FirstOrDefaultAsync(j => j.Id == id)
        ?? throw new DomainException($"Job {id} not found.", StatusCodes.Status404NotFound);

    public static async Task RecomputeAsync(AppDb db, Job job) => Recompute(job, await UnitMap(db));

    public static async Task<string> NextLegNumber(AppDb db, BusinessUnit unit) =>
        await db.NextNumber("LEG-" + unit.Code, $"{unit.LegPrefix ?? unit.Code}-{Clock.Today.Year}-", 4);
}
