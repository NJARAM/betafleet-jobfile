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

/// One master table on the prototype's Masters screen. Lookups are seeded reference tables offered only as dropdown options.
public record MasterDef(string Name, Type Type, string Label, string[] EditRoles, bool Lookup = false);

/// The prototype's Masters screen (trucks, trailers, drivers, customers), driven by the EF model: field types, required
/// flags, lengths, dropdown options and foreign keys come from the schema.
public static partial class MasterEndpoints
{
    const string O = Roles.OpsManager, F = Roles.Finance;

    public static readonly MasterDef[] Defs =
    [
        new("vehicles", typeof(Vehicle), "Trucks", [O]),
        new("trailers", typeof(Trailer), "Trailers", [O]),
        new("drivers", typeof(Driver), "Drivers", [O]),
        new("customers", typeof(Customer), "Customers", [O, F]),
        new("tyre-positions", typeof(TyrePosition), "Tyre positions", [], Lookup: true),
        new("vehicle-types", typeof(VehicleType), "Vehicle types", [], Lookup: true),
        new("suppliers", typeof(Supplier), "Suppliers", [], Lookup: true),
        new("countries", typeof(Country), "Countries", [], Lookup: true),
        new("currencies", typeof(Currency), "Currencies", [], Lookup: true)
    ];

    /// Roles & permissions as the API enforces them (None, View, Edit, Approve per module).
    static readonly string[] Modules = ["Job files", "Clearing", "Containers", "Filling masters", "Shipments & tracking", "Route master", "Billing", "Expenses", "Profitability", "Fleet", "Workshop", "Compliance"];
    static readonly Dictionary<string, string[]> Matrix = new()
    {
        [Roles.Clerk] =       ["Edit", "Edit", "Edit", "Edit", "Edit", "View", "View", "Edit", "View", "View", "Edit", "Edit"],
        [Roles.OpsManager] =  ["Approve", "Edit", "Edit", "Approve", "Edit", "Edit", "View", "Edit", "View", "Edit", "View", "Edit"],
        [Roles.UnitHead] =    ["Edit", "View", "View", "View", "View", "View", "View", "Approve", "View", "View", "View", "View"],
        [Roles.Finance] =     ["View", "View", "View", "View", "View", "View", "Approve", "Approve", "View", "View", "View", "View"],
        [Roles.Workshop] =    ["View", "View", "View", "View", "View", "View", "View", "View", "View", "Edit", "Approve", "Edit"],
        [Roles.Storekeeper] = ["View", "View", "View", "View", "View", "View", "View", "View", "View", "View", "Edit", "View"],
        [Roles.Driver] =      ["None", "None", "None", "None", "Edit", "None", "None", "None", "None", "None", "None", "None"],
        [Roles.Customer] =    ["View", "None", "View", "None", "View", "None", "View", "None", "None", "None", "None", "None"],
        [Roles.Admin] =       ["Approve", "Approve", "Approve", "Approve", "Approve", "Approve", "Approve", "Approve", "Approve", "Approve", "Approve", "Approve"]
    };

    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static void MapMasters(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/master").WithTags("Masters");
        g.MapGet("/roles", () => new { Modules, Roles = Matrix.Select(kv => new { Role = kv.Key, Levels = kv.Value }) });
        g.MapGet("/", (AppDb db, HttpContext ctx) =>
        {
            var actor = Actor.From(ctx);
            return Defs.Where(d => !d.Lookup).Select(d => new
            {
                d.Name, d.Label,
                CanEdit = !d.Lookup && (actor.Role == Roles.Admin || d.EditRoles.Contains(actor.Role)),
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

    static void RequireEdit(HttpContext ctx, MasterDef d)
    {
        if (d.Lookup) throw new DomainException($"{d.Label} are reference data and cannot be changed here.", 403);
        Actor.From(ctx).Require(d.EditRoles);
    }

    static async Task<IResult> Create(AppDb db, HttpContext ctx, string name, JsonElement body)
    {
        var d = Def(name); RequireEdit(ctx, d);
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
