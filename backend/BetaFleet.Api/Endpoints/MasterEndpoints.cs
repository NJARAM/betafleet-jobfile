using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using BetaFleet.Api.Data;
using BetaFleet.Api.Domain;
using BetaFleet.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Route = BetaFleet.Api.Domain.Route;

namespace BetaFleet.Api.Endpoints;

/// One master-data table on the admin screen: who may edit it, and whether rows may be added or deleted.
public record MasterDef(string Name, Type Type, string Label, string Group, string Description, string[] EditRoles, bool AllowCreate = true, bool AllowDelete = true);

/// Generic maintenance for every master-data table, driven by the EF model: field types, required flags, lengths,
/// dropdown options and foreign keys all come from the schema, so a new master table only needs one line in Defs.
public static partial class MasterEndpoints
{
    const string A = Roles.Admin, F = Roles.Finance, O = Roles.OpsManager, W = Roles.Workshop, S = Roles.Storekeeper;

    public static readonly MasterDef[] Defs =
    [
        new("business-units", typeof(BusinessUnit), "Business units", "Organisation", "Operating units a job file passes through. Codes are fixed; names, colours and stage labels can change.", [A], AllowCreate: false, AllowDelete: false),
        new("settings", typeof(SystemSetting), "System settings", "Organisation", "Tunable business rules: VAT, approval limits, tolerances, fleet thresholds.", [A], AllowCreate: false, AllowDelete: false),
        new("countries", typeof(Country), "Countries", "Organisation", "Countries for locations and customer addresses.", [A, O]),
        new("currencies", typeof(Currency), "Currencies", "Organisation", "Currencies and their rate to the base currency (USD).", [A, F]),
        new("locations", typeof(Location), "Locations", "Organisation", "Ports, ICDs, warehouses, empty depots, borders and cities.", [A, O]),
        new("customers", typeof(Customer), "Customers", "Parties", "Customer accounts, tax details, payment terms and credit limits.", [A, F, O]),
        new("suppliers", typeof(Supplier), "Suppliers & payees", "Parties", "Everyone BetaFleet pays: authorities, shipping lines, labour, subcontractors, parts vendors.", [A, F]),
        new("entry-types", typeof(EntryType), "Customs entry types", "Clearing & documents", "Customs regimes a clearing entry can be lodged under.", [A, O]),
        new("container-types", typeof(ContainerType), "Container types", "Clearing & documents", "ISO size-type codes for containers.", [A, O]),
        new("job-document-types", typeof(JobDocumentType), "Job document types", "Clearing & documents", "Documents a job file collects, and whether customers can see them.", [A, O]),
        new("charge-types", typeof(ChargeType), "Charge types (rate card)", "Finance", "Billable services and pass-through disbursements, with default rates.", [A, F]),
        new("expense-types", typeof(ExpenseType), "Expense types", "Finance", "What each unit may spend on a job, and whether it is normally recharged.", [A, F]),
        new("cost-items", typeof(CostItem), "Trip cost items", "Finance", "Lines a trip budget (filling master) is built from.", [A, F, O]),
        new("routes", typeof(Route), "Routes", "Routes", "Corridors trucks run, with distance, days and vehicle class.", [A, O]),
        new("route-cost-lines", typeof(RouteCostLine), "Route cost lines", "Routes", "Standard quantity × rate per truck for each cost item on each route.", [A, O, F]),
        new("route-stops", typeof(RouteStop), "Route stops", "Routes", "Check-in points along each route for tracking and the driver app.", [A, O]),
        new("vehicle-types", typeof(VehicleType), "Vehicle types", "Fleet", "Truck, rigid, van and trailer classes.", [A, O]),
        new("vehicles", typeof(Vehicle), "Vehicles", "Fleet", "Own and subcontracted trucks, rigids and vans.", [A, O]),
        new("trailers", typeof(Trailer), "Trailers", "Fleet", "Trailers that pair with horses.", [A, O]),
        new("drivers", typeof(Driver), "Drivers", "Fleet", "Own and subcontractor drivers.", [A, O]),
        new("compliance-doc-types", typeof(ComplianceDocType), "Compliance document types", "Fleet", "Licences, insurance and permits tracked per vehicle or driver.", [A, O]),
        new("mechanics", typeof(Mechanic), "Mechanics", "Workshop", "Workshop staff tasks can be assigned to.", [A, W]),
        new("inspection-categories", typeof(InspectionCategory), "Inspection sections", "Workshop", "Checklist sections, also used as task categories, with the default mechanic.", [A, W]),
        new("inspection-items", typeof(InspectionItem), "Inspection checklist items", "Workshop", "What an inspection checks, and the part usually needed when it fails.", [A, W]),
        new("parts", typeof(Part), "Parts", "Workshop", "Spare parts catalogue, bins, stock, cost and reorder levels.", [A, W, S]),
        new("tyre-sizes", typeof(TyreSize), "Tyre sizes", "Workshop", "Tyre sizes in use and their standard cost.", [A, W]),
        new("tyre-positions", typeof(TyrePosition), "Tyre positions", "Workshop", "Wheel positions on trucks and trailers and the size each takes.", [A, W])
    ];

    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static void MapMaster(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/master").WithTags("Master data");
        g.MapGet("/", (AppDb db, HttpContext ctx) =>
        {
            var actor = Actor.From(ctx);
            return Defs.Select(d => new
            {
                d.Name, d.Label, d.Group, d.Description, d.AllowCreate, d.AllowDelete,
                CanEdit = actor.Role == Roles.Admin || d.EditRoles.Contains(actor.Role),
                Fields = Fields(db, d)
            });
        });
        g.MapGet("/{name}", async (AppDb db, string name) =>
        {
            var d = Def(name);
            var rows = await ListOf(db, d.Type);
            var props = Props(db, d);
            var order = props.FirstOrDefault(p => p.Name == "SortOrder") ?? DisplayProp(db, d.Type);
            return rows.OrderBy(r => order.PropertyInfo!.GetValue(r)).Select(r => ToRow(r, props));
        });
        g.MapGet("/{name}/options", async (AppDb db, string name) =>
        {
            var d = Def(name);
            var key = Key(db, d.Type); var disp = DisplayProp(db, d.Type);
            var code = Props(db, d).FirstOrDefault(p => p.Name == "Code" && p != key);
            var active = d.Type.GetProperty("Active");
            return (await ListOf(db, d.Type)).Select(r => new
            {
                Value = key.PropertyInfo!.GetValue(r),
                Label = (code is not null ? code.PropertyInfo!.GetValue(r) + " · " : "") + disp.PropertyInfo!.GetValue(r) + (key != disp && code is null && key.ClrType == typeof(string) ? $" ({key.PropertyInfo!.GetValue(r)})" : ""),
                Active = active is null || (bool)active.GetValue(r)!
            }).OrderBy(o => o.Label);
        });
        g.MapPost("/{name}", Create);
        g.MapPut("/{name}/{id}", Update);
        g.MapDelete("/{name}/{id}", Delete);
    }

    static MasterDef Def(string name) => Defs.FirstOrDefault(d => d.Name == name) ?? throw new DomainException($"Unknown master table '{name}'.", 404);

    static IEntityType Entity(AppDb db, Type t) => db.Model.FindEntityType(t)!;
    /// Mapped properties in the order the class declares them (EF lists them alphabetically), so Code and Name lead.
    static List<IProperty> Props(AppDb db, MasterDef d)
    {
        var order = d.Type.GetProperties().Select(p => p.Name).ToList();
        return Entity(db, d.Type).GetProperties().Where(p => p.PropertyInfo is not null).OrderBy(p => order.IndexOf(p.Name)).ToList();
    }
    static IProperty Key(AppDb db, Type t) => Entity(db, t).FindPrimaryKey()!.Properties[0];
    static IProperty DisplayProp(AppDb db, Type t)
    {
        var e = Entity(db, t);
        return e.FindProperty("Name") ?? e.FindProperty("Reg") ?? e.FindProperty("Key") ?? e.FindProperty("Code") ?? Key(db, t);
    }

    static object Fields(AppDb db, MasterDef d)
    {
        var e = Entity(db, d.Type);
        var key = Key(db, d.Type);
        return Props(db, d).Select(p =>
        {
            var fk = p.GetContainingForeignKeys().FirstOrDefault();
            var refDef = fk is null ? null : Defs.FirstOrDefault(x => x.Type == fk.PrincipalEntityType.ClrType);
            var t = Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType;
            return new
            {
                Name = Camel(p.Name),
                Label = Label(p.Name, fk is not null),
                Type = refDef is not null ? "ref" : t == typeof(bool) ? "bool" : t == typeof(int) ? "int" : t == typeof(decimal) ? "decimal" : t == typeof(DateOnly) ? "date" : "text",
                Ref = refDef?.Name,
                Required = IsRequired(p, key),
                IsKey = p == key,
                Generated = p == key && p.ValueGenerated != ValueGenerated.Never && t == typeof(int),
                ReadOnly = p.PropertyInfo!.GetCustomAttribute<SystemManagedAttribute>() is not null,
                MaxLength = p.GetMaxLength(),
                Options = p.PropertyInfo!.GetCustomAttribute<OptionsAttribute>()?.Values
            };
        });
    }

    /// Text is required only when the C# property says so (`required`); a non-nullable text with a default ("") is optional.
    /// References are required when the foreign key is not nullable. Numbers and flags always have a value.
    static bool IsRequired(IProperty p, IProperty key)
    {
        if (p == key && p.ValueGenerated != ValueGenerated.Never) return false;
        if (p.IsForeignKey()) return !p.IsNullable;
        if (p.ClrType != typeof(string)) return false;
        return p.PropertyInfo!.GetCustomAttributes().Any(a => a.GetType().Name == "RequiredMemberAttribute");
    }

    static Dictionary<string, object?> ToRow(object entity, List<IProperty> props) => props.ToDictionary(p => Camel(p.Name), p => p.PropertyInfo!.GetValue(entity));

    static async Task<List<object>> ListOf(AppDb db, Type t) =>
        (List<object>)await (Task<List<object>>)typeof(MasterEndpoints).GetMethod(nameof(ListGeneric), BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(t).Invoke(null, [db])!;
    static async Task<List<object>> ListGeneric<T>(AppDb db) where T : class => (await db.Set<T>().AsNoTracking().ToListAsync()).Cast<object>().ToList();

    /// Copies the posted values onto the entity: every editable scalar field, typed from the schema, then validates.
    static void Apply(AppDb db, MasterDef d, object entity, JsonElement body, bool isNew)
    {
        var key = Key(db, d.Type);
        foreach (var p in Props(db, d))
        {
            var pi = p.PropertyInfo!;
            if (pi.GetCustomAttribute<SystemManagedAttribute>() is not null) continue;
            if (p == key && (!isNew || p.ValueGenerated != ValueGenerated.Never)) continue; // keys are set once; identity keys never
            if (!body.TryGetProperty(Camel(p.Name), out var v)) continue;
            object? value;
            try { value = v.ValueKind == JsonValueKind.Null ? null : v.Deserialize(p.ClrType, Json); }
            catch (JsonException) { throw new DomainException($"{Label(p.Name, false)}: not a valid value.", 400); }
            if (value is string s) value = s.Trim() is var trimmed && trimmed.Length == 0 && p.IsNullable ? null : trimmed;
            if (value is null && p.ClrType == typeof(string) && !p.IsNullable) value = ""; // optional text stored as empty, never NULL
            pi.SetValue(entity, value);
        }
        foreach (var p in Props(db, d))
        {
            var val = p.PropertyInfo!.GetValue(entity);
            var label = Label(p.Name, p.IsForeignKey());
            if (IsRequired(p, Key(db, d.Type)) && (val is null || val is string sv && string.IsNullOrWhiteSpace(sv))) throw new DomainException($"{label} is required.", 400);
            if (val is string str && p.GetMaxLength() is { } max && str.Length > max) throw new DomainException($"{label} is longer than {max} characters.", 400);
            if (val is string o && p.PropertyInfo!.GetCustomAttribute<OptionsAttribute>() is { } opts && !opts.Values.Contains(o)) throw new DomainException($"{label} must be one of: {string.Join(", ", opts.Values)}.", 400);
            if (val is decimal dec && dec < 0 || val is int i && i < 0 && !p.IsForeignKey()) throw new DomainException($"{label} cannot be negative.", 400);
        }
    }

    static object ParseKey(AppDb db, Type t, string id)
    {
        var k = Key(db, t);
        try { return k.ClrType == typeof(int) ? int.Parse(id) : id; }
        catch (FormatException) { throw new DomainException("Invalid id.", 400); }
    }

    static void RequireEdit(HttpContext ctx, MasterDef d) => Actor.From(ctx).Require(d.EditRoles);

    static async Task<IResult> Create(AppDb db, HttpContext ctx, string name, JsonElement body)
    {
        var d = Def(name); RequireEdit(ctx, d);
        if (!d.AllowCreate) throw new DomainException($"New {d.Label.ToLowerInvariant()} cannot be added here.", 400);
        var entity = Activator.CreateInstance(d.Type)!;
        Apply(db, d, entity, body, isNew: true);
        db.Add(entity);
        var key = Key(db, d.Type);
        db.Log("Master", $"{name}", Actor.From(ctx), $"Created {key.PropertyInfo!.GetValue(entity)}");
        await db.SaveChangesAsync();
        return Results.Ok(ToRow(entity, Props(db, d)));
    }

    static async Task<IResult> Update(AppDb db, HttpContext ctx, string name, string id, JsonElement body)
    {
        var d = Def(name); RequireEdit(ctx, d);
        var entity = await db.FindAsync(d.Type, ParseKey(db, d.Type, id)) ?? throw new DomainException("Record not found.", 404);
        Apply(db, d, entity, body, isNew: false);
        db.Log("Master", $"{name}/{id}", Actor.From(ctx), "Updated");
        await db.SaveChangesAsync();
        return Results.Ok(ToRow(entity, Props(db, d)));
    }

    static async Task<IResult> Delete(AppDb db, HttpContext ctx, string name, string id)
    {
        var d = Def(name); RequireEdit(ctx, d);
        if (!d.AllowDelete) throw new DomainException($"{d.Label} cannot be deleted. Deactivate or edit instead.", 400);
        var entity = await db.FindAsync(d.Type, ParseKey(db, d.Type, id)) ?? throw new DomainException("Record not found.", 404);
        db.Remove(entity);
        db.Log("Master", $"{name}/{id}", Actor.From(ctx), "Deleted");
        await db.SaveChangesAsync(); // a row still in use fails with a foreign-key error: "in use — deactivate instead"
        return Results.NoContent();
    }

    static string Camel(string s) => char.ToLowerInvariant(s[0]) + s[1..];

    static readonly Dictionary<string, string> Special = new()
    {
        ["Teu"] = "TEU", ["VatNo"] = "VAT no.", ["TaxPin"] = "Tax PIN (TIN)", ["GlAccount"] = "GL account", ["RateToBase"] = "Rate to USD",
        ["OutKm"] = "Outbound km", ["ReturnKm"] = "Return km", ["PctOfRoute"] = "% of route", ["LengthFt"] = "Length (ft)", ["Seq"] = "Order",
        ["OdometerKm"] = "Odometer (km)", ["NextServiceKm"] = "Next service (km)", ["LegPrefix"] = "Leg number prefix", ["IsOperational"] = "Has a job leg",
        ["OwnerSupplierId"] = "Owner (subcontracted)", ["EmployerSupplierId"] = "Employer (subcontractor)", ["DefaultPartCode"] = "Usual part",
        ["CrossBorder"] = "Cross-border", ["CrossBorderOnly"] = "Cross-border vehicles only"
    };

    static string Label(string name, bool isFk)
    {
        if (Special.TryGetValue(name, out var s)) return s;
        var n = isFk ? MyRegex().Replace(name, "") : name;
        var words = Regex.Replace(n, "(?<!^)([A-Z])", " $1").ToLowerInvariant();
        return char.ToUpperInvariant(words[0]) + words[1..];
    }

    [GeneratedRegex("(Code|Id|Reg)$")]
    private static partial Regex MyRegex();
}
