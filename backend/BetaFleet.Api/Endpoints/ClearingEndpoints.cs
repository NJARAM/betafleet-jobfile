using BetaFleet.Api.Data;
using BetaFleet.Api.Domain;
using BetaFleet.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BetaFleet.Api.Endpoints;

public record AdvanceClearingRequest(string? EntryNo);
public record ContainerUpdateRequest(string Status, int? DepotId, string? Note);
public record AddContainerRequest(string ClearingId, string Number, string ContainerTypeCode, DateOnly DischargedOn);

public static class ClearingEndpoints
{
    public static void MapClearing(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/clearing").WithTags("Clearing & Forwarding");
        g.MapGet("/", async (AppDb db) =>
        {
            var rows = await db.ClearingEntries.Include(c => c.EntryType)
                .Join(db.Jobs, c => c.JobId, j => j.Id, (c, j) => new { c, Customer = j.Customer.Name })
                .OrderBy(x => x.c.Stage).ThenByDescending(x => x.c.Id).ToListAsync();
            return rows.Select(r => new
            {
                r.c.Id, r.c.JobId, r.Customer, EntryNo = r.c.EntryNo ?? "Not yet lodged", EntryType = r.c.EntryType!.Name, r.c.EntryTypeCode, r.c.Containers,
                r.c.Stage, StageName = ClearingEntry.Stages[r.c.Stage], NextUnit = r.c.NextUnitCode ?? "X", r.c.HandedOver, Stages = ClearingEntry.Stages
            });
        });
        g.MapPost("/{id}/advance", Advance);

        var c = api.MapGroup("/containers").WithTags("Container tracking");
        c.MapGet("/", async (AppDb db) =>
        {
            var free = await new AppSettings(db).Int(AppSettings.ContainerFreeDays);
            var list = await db.Containers.Include(x => x.Events).Include(x => x.ContainerType).Include(x => x.Depot).OrderBy(x => x.JobId).ThenBy(x => x.Number).ToListAsync();
            return list.Select(x => ContainerRow(x, free));
        });
        c.MapPost("/", AddContainer);
        c.MapPut("/{id:int}", UpdateContainer);
    }

    public static object ContainerRow(Container x, int freeDays)
    {
        var end = x.ReturnedOn ?? Clock.Today;
        var days = end.DayNumber - x.DischargedOn.DayNumber;
        var detention = Math.Max(0, days - freeDays);
        return new
        {
            x.Id, x.JobId, x.ClearingId, x.Number, Size = x.ContainerType?.Name ?? x.ContainerTypeCode, x.ContainerTypeCode, x.Status, x.DischargedOn, x.ReturnedOn,
            Depot = x.Depot?.Name, x.DepotId, DaysOut = days, FreeDays = freeDays, DetentionDays = detention,
            DetentionState = x.ReturnedOn is not null ? (detention > 0 ? "Returned late" : "Returned") : detention > 0 ? "In detention" : days >= freeDays - 3 ? "Free time ending" : "Within free time",
            Events = x.Events.OrderBy(e => e.Date).ThenBy(e => e.Id).Select(e => new { e.Date, e.Text })
        };
    }

    static async Task<IResult> Advance(AppDb db, HttpContext ctx, string id, AdvanceClearingRequest r)
    {
        var actor = Actor.From(ctx);
        actor.Require(Roles.Clerk, Roles.UnitHead);
        var e = await db.ClearingEntries.Include(x => x.EntryType).FirstOrDefaultAsync(x => x.Id == id) ?? throw new DomainException("Clearing entry not found.", 404);
        if (e.Stage >= ClearingEntry.Stages.Length - 1) throw new DomainException("This entry is already gated out.");
        if (e.Stage == 0)
        {
            if (string.IsNullOrWhiteSpace(r.EntryNo)) throw new DomainException("Enter the customs entry (TANSAD) number to lodge.", 400);
            e.EntryNo = r.EntryNo.Trim();
        }
        e.Stage++;
        var stage = ClearingEntry.Stages[e.Stage];
        db.AddTimeline(e.JobId, Units.Clearing, $"{e.EntryType!.Name} entry: {stage.ToLowerInvariant()}", $"{e.Id} · {e.EntryNo}");

        var job = await JobRules.LoadForUpdate(db, e.JobId);
        var leg = job.Legs.FirstOrDefault(l => l.UnitCode == Units.Clearing);
        var entries = await db.ClearingEntries.Where(x => x.JobId == e.JobId).ToListAsync();
        if (leg is not null)
        {
            leg.ProgressPct = (int)Math.Round(entries.Average(x => x.Stage) / (ClearingEntry.Stages.Length - 1) * 100);
            leg.Status = entries.All(x => x.Stage >= ClearingEntry.ReleasedStage) ? "Completed" : stage;
            if (leg.Status == "Completed") leg.ProgressPct = 100;
            leg.Summary = $"{entries.Count(x => x.Stage >= ClearingEntry.ReleasedStage)} of {entries.Count} entries released";
        }

        // Release hands the cargo to the next unit automatically.
        if (e.Stage == ClearingEntry.ReleasedStage && !e.HandedOver)
        {
            e.HandedOver = true;
            if (e.NextUnitCode is { } next)
            {
                var name = (await db.BusinessUnits.FindAsync(next))!.Name;
                db.Handoffs.Add(new Handoff
                {
                    UnitCode = next, JobId = e.JobId, FromUnitCode = Units.Clearing, CreatedAt = DateTimeOffset.UtcNow,
                    Title = next switch { Units.Warehousing => $"Receive {e.Containers} into warehouse", Units.Transit => $"Plan trucks for {e.Containers}", _ => $"Deliver {e.Containers}" },
                    Note = $"{e.EntryType.Name} entry {e.EntryNo} released {Clock.Today:dd MMM}"
                });
                db.AddTimeline(e.JobId, Units.Clearing, $"Released → hand-over to {name}", e.Id);
            }
        }
        await JobRules.RecomputeAsync(db, job);
        db.Log("Clearing", id, actor, $"Stage → {stage}");
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    static async Task<IResult> AddContainer(AppDb db, HttpContext ctx, AddContainerRequest r)
    {
        Actor.From(ctx).Require(Roles.Clerk, Roles.UnitHead);
        var entry = await db.ClearingEntries.Get(r.ClearingId, "Clearing entry");
        var type = await db.ContainerTypes.FindAsync(r.ContainerTypeCode);
        if (type is null || !type.Active) throw new DomainException("Pick a container type from the list.", 400);
        var no = (r.Number ?? "").Replace(" ", "").ToUpperInvariant();
        if (!Iso6346.IsValid(no)) throw new DomainException($"{r.Number} is not a valid ISO 6346 container number (check digit).", 400);
        if (await db.Containers.AnyAsync(x => x.Number == no)) throw new DomainException($"{no} is already tracked.");
        var c = new Container { JobId = entry.JobId, ClearingId = entry.Id, Number = no, ContainerTypeCode = type.Code, Status = "At port", DischargedOn = r.DischargedOn };
        c.Events.Add(new ContainerEvent { Date = r.DischargedOn, Text = "Discharged at port" });
        db.Containers.Add(c);
        await db.SaveChangesAsync();
        c.ContainerType = type;
        return Results.Created($"/api/containers/{c.Id}", ContainerRow(c, await new AppSettings(db).Int(AppSettings.ContainerFreeDays)));
    }

    static async Task<IResult> UpdateContainer(AppDb db, HttpContext ctx, int id, ContainerUpdateRequest r)
    {
        var actor = Actor.From(ctx);
        actor.Require(Roles.Clerk, Roles.UnitHead);
        var c = await db.Containers.Include(x => x.Events).Include(x => x.ContainerType).Include(x => x.Depot).FirstOrDefaultAsync(x => x.Id == id) ?? throw new DomainException("Container not found", 404);
        if (c.ReturnedOn is not null) throw new DomainException("Empty already returned; the container is closed.");
        c.Status = r.Status;
        string? depotName = null;
        if (r.Status == "Empty returned")
        {
            var depot = r.DepotId is null ? null : await db.Locations.FindAsync(r.DepotId);
            if (depot is null || depot.Type != "Empty depot") throw new DomainException("Pick the empty depot.", 400);
            c.ReturnedOn = Clock.Today; c.DepotId = depot.Id; c.Depot = depot; depotName = depot.Name;
        }
        c.Events.Add(new ContainerEvent { Date = Clock.Today, Text = r.Status + (depotName is not null ? $" · {depotName}" : "") + (r.Note is { Length: > 0 } ? $" · {r.Note}" : "") });
        db.Log("Container", c.Number, actor, $"Status → {r.Status}");
        await db.SaveChangesAsync();
        return Results.Ok(ContainerRow(c, await new AppSettings(db).Int(AppSettings.ContainerFreeDays)));
    }
}

public static class Iso6346
{
    /// Validates the check digit of an ISO 6346 container number (4 letters + 6 digits + check digit).
    public static bool IsValid(string no) =>
        no.Length == 11 && no[..4].All(char.IsAsciiLetterUpper) && no[4..].All(char.IsAsciiDigit) && CheckDigit(no[..10]) == no[10] - '0';

    public static int CheckDigit(string first10)
    {
        var sum = 0;
        for (var i = 0; i < 10; i++) sum += Value(first10[i]) * (1 << i);
        return sum % 11 % 10;
    }

    static int Value(char ch)
    {
        if (char.IsAsciiDigit(ch)) return ch - '0';
        var v = 10;
        for (var c = 'A'; c < ch; c++) { v++; if (v % 11 == 0) v++; }
        return v;
    }
}
