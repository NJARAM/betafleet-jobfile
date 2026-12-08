using BetaFleet.Api.Domain;
using BetaFleet.Api.Endpoints;
using BetaFleet.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Route = BetaFleet.Api.Domain.Route;

namespace BetaFleet.Api.Data;

/// Sample data carried over from the BetaFleet Job File prototype. Runs once, on a database with no jobs,
/// after ReferenceSeed has created the master data it points at.
public static class Seed
{
    static DateOnly D(int month, int day) => new(2026, month, day);
    // Times are written in East Africa Time and stored as UTC (Npgsql only accepts UTC for timestamptz).
    static DateTimeOffset T(int month, int day, int h, int m) => new DateTimeOffset(2026, month, day, h, m, 0, TimeSpan.FromHours(3)).ToUniversalTime();

    public static async Task RunAsync(AppDb db)
    {
        if (await db.Jobs.AnyAsync()) return;
        // All or nothing: a failure part-way must not leave half the sample data behind (the next start would then skip seeding).
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            await Populate(db);
            await tx.CommitAsync();
        });
    }

    static async Task Populate(AppDb db)
    {
        var today = Clock.Today;
        var loc = await db.Locations.ToDictionaryAsync(l => l.Code, l => l.Id);

        // ---------- parties ----------
        var cust = new (string Code, string Name, decimal Limit, decimal Open, string Cty)[]
        {
            ("KMC", "Kilimanjaro Mining Company", 60000, 41200, "TZ"), ("EVD", "Everdigitio Ltd", 30000, 6200, "TZ"), ("MAS", "Mbeya Agro Supplies", 25000, 472, "TZ"),
            ("CBT", "Copperbelt Traders", 50000, 12800, "ZM"), ("BRL", "Bahari Retail Ltd", 20000, 3100, "TZ"), ("ZNB", "Zanzi Beverages", 15000, 0, "TZ"),
            ("AHD", "Afya Health Distributors", 10000, 0, "TZ"), ("JUA", "Jua Power Ltd", 20000, 0, "TZ")
        };
        db.Customers.AddRange(cust.Select((c, i) => new Customer
        {
            Code = c.Code, Name = c.Name, CreditLimit = c.Limit, OpenBalance = c.Open, CountryCode = c.Cty, TaxPin = $"1{i + 10}-{300 + i * 7}-{500 + i * 13}",
            Email = $"accounts@{c.Code.ToLowerInvariant()}.example", PaymentTermsDays = 30
        }));
        var supp = new (string Code, string Name, string Cat)[]
        {
            ("TRA", "Tanzania Revenue Authority", "Government"), ("TPA", "Tanzania Ports Authority", "Port & terminal"), ("KICD", "Kilimanjaro ICD", "Port & terminal"),
            ("BSA", "Bahari Shipping Agencies", "Shipping line"), ("NCA", "Nakonde clearing agent", "Clearing agent"), ("KCL", "Kurasini casual labour team", "Labour"),
            ("MEH", "Mzizima Equipment Hire", "Equipment hire"), ("KSS", "Kurasini service station", "Fuel"), ("DEM", "Demeter Haulage Ltd", "Transport subcontractor"),
            ("ATR", "Africa Tyre Retreaders", "Parts & tyres"), ("MTP", "Mwenge Truck Parts", "Parts & tyres")
        };
        db.Suppliers.AddRange(supp.Select(s => new Supplier { Code = s.Code, Name = s.Name, Category = s.Cat }));
        await db.SaveChangesAsync();
        var C = await db.Customers.ToDictionaryAsync(c => c.Name, c => c.Id);
        var S = await db.Suppliers.ToDictionaryAsync(s => s.Name, s => s.Id);

        // ---------- fleet ----------
        db.Trailers.AddRange(new[] { "441", "442", "445", "448", "451", "452", "455", "461", "463" }
            .Select(n => new Trailer { Reg = $"T {n} DLB", FleetNo = $"TR-{n}", VehicleTypeCode = "TRL-SKEL-40" }));
        var drivers = new (string Name, string Notes, bool Sub)[]
        {
            ("D. Lyimo", "", false), ("M. Tembo", "", false), ("A. Mfinanga", "", false), ("E. Mwakyusa", "", true), ("J. Nyirenda", "", true),
            ("B. Shirima", "", false), ("P. Banda", "", false), ("S. Ngowi", "", false), ("K. Phiri", "", false), ("H. Mushi", "Rigid only", false),
            ("A. Kombo", "Rigid only", false), ("S. Mrema", "Rigid only", false), ("J. Mallya", "Courier van", false)
        };
        db.Drivers.AddRange(drivers.Select((d, i) => new Driver { Name = d.Name, Notes = d.Notes, LicenceNo = $"DL-{40210 + i * 37}", Phone = $"+255 7{54 + i} {100 + i * 11} {300 + i * 7}", EmployerSupplierId = d.Sub ? S["Demeter Haulage Ltd"] : null }));
        await db.SaveChangesAsync();
        var Dr = await db.Drivers.ToDictionaryAsync(d => d.Name, d => d.Id);

        Vehicle V(string reg, string fleet, string type, string status, string? driver, string? trailer, int? odo, int? svc, bool sub = false) => new()
        {
            Reg = reg, FleetNo = fleet, VehicleTypeCode = type, Status = status, DefaultDriverId = driver is null ? null : Dr[driver], DefaultTrailerReg = trailer,
            OdometerKm = odo, NextServiceKm = svc, OwnerSupplierId = sub ? S["Demeter Haulage Ltd"] : null
        };
        var vehicles = new[]
        {
            V("T 928 E2E", "FL-028", "HORSE-6X4", "On trip", "P. Banda", "T 441 DLB", 412880, 420000),
            V("T 929 E2E", "FL-029", "HORSE-6X4", "On trip", "S. Ngowi", "T 442 DLB", 388140, 390000),
            V("T 930 E2E", "FL-030", "HORSE-6X4", "On trip", "K. Phiri", "T 451 DLB", 301560, 310000),
            V("T 931 E2E", "FL-031", "HORSE-6X4", "In workshop", null, "T 448 DLB", 356900, 360000),
            V("T 932 E2E", "FL-032", "HORSE-6X4", "Available", "D. Lyimo", "T 455 DLB", 244310, 250000),
            V("T 933 E2E", "FL-033", "HORSE-6X4", "Available", "M. Tembo", "T 445 DLB", 238410, 250000),
            V("T 934 E2E", "FL-034", "HORSE-6X4", "Available", "B. Shirima", "T 452 DLB", 248800, 260000),
            V("T 903 DEM", "SUB-03", "HORSE-6X4", "On trip", "E. Mwakyusa", "T 461 DLB", null, null, true),
            V("T 905 DEM", "SUB-05", "HORSE-6X4", "Available", "J. Nyirenda", "T 463 DLB", null, null, true),
            V("T 412 DLX", "FL-112", "RIGID-10T", "Available", "H. Mushi", null, 98420, 100000),
            V("T 207 DMK", "FL-107", "RIGID-7T", "Assigned", "A. Kombo", null, 61200, 70000),
            V("T 356 DKQ", "FL-115", "RIGID-10T", "Available", "S. Mrema", null, 142060, 150000),
            V("T 118 DNR", "FL-118", "VAN-1.5T", "On trip", "J. Mallya", null, 54310, 60000)
        };
        db.Vehicles.AddRange(vehicles);
        await db.SaveChangesAsync();

        // Compliance: every applicable document type for every vehicle and driver, dates relative to today so expiry states stay meaningful.
        var docTypes = await db.ComplianceDocTypes.ToListAsync();
        var vtypes = await db.VehicleTypes.ToDictionaryAsync(v => v.Code);
        for (var i = 0; i < vehicles.Length; i++)
        {
            var vt = vtypes[vehicles[i].VehicleTypeCode];
            var types = docTypes.Where(t => t.AppliesTo == "Vehicle" && (!t.CrossBorderOnly || vt.CrossBorder)).ToList();
            for (var k = 0; k < types.Count; k++)
                db.ComplianceDocs.Add(new ComplianceDoc { DocTypeId = types[k].Id, VehicleReg = vehicles[i].Reg, Reference = $"{types[k].Name[..3].ToUpperInvariant()}-{4400 + i * 10 + k}", ExpiresOn = today.AddDays(60 + (i * 53 + k * 97) % 420) });
        }
        var dtypes = docTypes.Where(t => t.AppliesTo == "Driver").ToList();
        for (var i = 0; i < drivers.Length; i++)
            for (var k = 0; k < dtypes.Count; k++)
                db.ComplianceDocs.Add(new ComplianceDoc { DocTypeId = dtypes[k].Id, DriverId = Dr[drivers[i].Name], Reference = $"DRV-{7100 + i * 10 + k}", ExpiresOn = today.AddDays(90 + (i * 71 + k * 113) % 600) });
        await db.SaveChangesAsync();
        async Task Expiry(string? reg, string? driver, string doc, int days)
        {
            var typeId = docTypes.First(t => t.Name == doc).Id; int? did = driver is null ? null : Dr[driver];
            (await db.ComplianceDocs.FirstAsync(d => d.DocTypeId == typeId && d.VehicleReg == reg && d.DriverId == did)).ExpiresOn = today.AddDays(days);
        }
        await Expiry("T 929 E2E", null, "Insurance", 14);
        await Expiry("T 931 E2E", null, "Inspection certificate", -11);
        await Expiry("T 934 E2E", null, "COMESA yellow card", 24);
        await Expiry("T 903 DEM", null, "COMESA yellow card", 9);
        await Expiry(null, "J. Nyirenda", "Driving licence (Class E)", 19);
        await Expiry(null, "A. Mfinanga", "Medical certificate", -27);
        await Expiry(null, "S. Ngowi", "Passport", 28);

        // ---------- routes ----------
        var items = await db.CostItems.ToDictionaryAsync(c => c.Code);
        Route R(string code, string name, string from, string to, string via, int km, int days, string type, string vt, decimal toll, int borders, bool escort, DateOnly eff, DateOnly review, int ver, (string Loc, int Pct)[] stops)
        {
            var r = new Route { Code = code, Name = name, OriginId = loc[from], DestinationId = loc[to], Via = via, OutKm = km, ReturnKm = km, Days = days, RouteType = type, VehicleTypeCode = vt, EscortRequired = escort, EffectiveFrom = eff, ReviewOn = review, Version = ver };
            (string Item, decimal Qty, decimal Rate)[] lines =
            [
                ("MIL", km, items["MIL"].DefaultRate), ("RET", km, items["RET"].DefaultRate), ("FUEL", Math.Round(km / 2m), items["FUEL"].DefaultRate),
                ("TOLL", toll > 0 ? 1 : 0, toll), ("BORD", borders, items["BORD"].DefaultRate), ("SUB", days, items["SUB"].DefaultRate), ("WB", 1, items["WB"].DefaultRate),
                ("PARK", 3, items["PARK"].DefaultRate), ("ESC", escort ? 1 : 0, items["ESC"].DefaultRate), ("INS", 1, items["INS"].DefaultRate), ("CONT", 1, items["CONT"].DefaultRate)
            ];
            r.CostLines.AddRange(lines.Select(l => new RouteCostLine { RouteCode = code, CostItemCode = l.Item, Qty = l.Qty, Rate = l.Rate }));
            r.Stops.AddRange(stops.Select((s, i) => new RouteStop { RouteCode = code, Seq = i + 1, LocationId = loc[s.Loc], PctOfRoute = s.Pct }));
            return r;
        }
        db.Routes.AddRange(
            R("DSM-LUN-TUN", "Dar es Salaam → Lusaka", "DAR-PORT", "LUN", "Morogoro · Iringa · Mbeya · Tunduma/Nakonde border", 1950, 5, "Transit", "HORSE-6X4", 85, 2, false, D(10, 1), D(12, 31), 3,
                [("DAR", 0), ("MOR", 10), ("IRI", 26), ("MBY", 43), ("TUN", 48), ("MPK", 70), ("KAP", 90), ("LUN", 100)]),
            R("DSM-KAS-MOK", "Dar es Salaam → Kasumbalesa", "DAR-PORT", "KAS", "Tunduma · Mokambo border", 2010, 6, "Cross-border", "HORSE-6X4", 95, 2, true, D(10, 1), D(12, 31), 2,
                [("DAR", 0), ("MBY", 42), ("TUN", 47), ("KAP", 80), ("MOK", 92), ("KAS", 100)]),
            R("DSM-KGL-RUS", "Dar es Salaam → Kigali", "DAR-PORT", "KGL", "Dodoma · Rusumo border", 1460, 4, "Transit", "HORSE-6X4", 70, 2, false, D(9, 1), D(11, 30), 4,
                [("DAR", 0), ("DOD", 31), ("RUS", 86), ("KGL", 100)]),
            R("DSM-LOC-10T", "Dar es Salaam local", "DAR-PORT", "DAR", "Port · Kurasini · Mikocheni · Mbezi", 60, 1, "Local", "RIGID-10T", 0, 0, false, D(10, 1), new DateOnly(2027, 3, 31), 1,
                [("DAR-PORT", 0), ("DAR", 100)]));
        await db.SaveChangesAsync();

        // ---------- jobs ----------
        Job J(string id, string c, string reference, string cargo, string stage, int pct, string owner, DateOnly opened, DateOnly? eta, string alert = "", string cargoType = "Containerised", string dir = "Import") =>
            new() { Id = id, CustomerId = C[c], Reference = reference, Cargo = cargo, Stage = stage, ProgressPct = pct, OwnerName = owner, OpenedOn = opened, EtaDate = eta, Alert = alert, CargoType = cargoType, Direction = dir };
        var jobs = new[]
        {
            J("JOB-2026-00483", "Zanzi Beverages", "BL ONEU-5531288", "1 × 20′ bottling spares", "Customs", 5, "A. Said", D(11, 10), null, "Import permit pending"),
            J("JOB-2026-00481", "Kilimanjaro Mining Company", "BL MSKU-DAR-2611042", "5 × 40′ mining spares", "In transit", 72, "R. Mollel", D(10, 28), D(11, 14), "1 truck held at Tunduma"),
            J("JOB-2026-00480", "Afya Health Distributors", "Courier · 12 parcels", "12 parcels medical supplies", "Distribution", 70, "H. Mushi", D(11, 9), D(11, 11), cargoType: "Loose cargo", dir: "Local"),
            J("JOB-2026-00479", "Everdigitio Ltd", "BL COSU-6402188", "2 × 20′ IT equipment", "In transit", 58, "J. Kimaro", D(10, 30), D(11, 15)),
            J("JOB-2026-00478", "Copperbelt Traders", "BL MAEU-2395140", "2 × 40′ copper cathode returns", "In transit", 40, "J. Kimaro", D(11, 1), D(11, 18), "Waiting for trucks", dir: "Transit"),
            J("JOB-2026-00476", "Mbeya Agro Supplies", "BL MAEU-23950771", "1,200 bags fertiliser", "Distribution", 80, "R. Mollel", D(10, 24), D(11, 13)),
            J("JOB-2026-00474", "Jua Power Ltd", "UCR 26-DAR-04388", "72 pallets solar panels", "Warehouse", 50, "M. Juma", D(10, 22), null, cargoType: "Loose cargo", dir: "Local"),
            J("JOB-2026-00472", "Copperbelt Traders", "BL CMDU-8812044", "3 × 40′ steel coils", "Customs", 25, "A. Said", D(11, 3), D(11, 20), "T1 transit bond pending", dir: "Transit"),
            J("JOB-2026-00468", "Bahari Retail Ltd", "UCR 26-DAR-04412", "140 pallets FMCG", "Warehouse", 45, "M. Juma", D(10, 21), null, cargoType: "Loose cargo", dir: "Local"),
            J("JOB-2026-00465", "Zanzi Beverages", "BL ONEU-5530917", "1 × 20′ aluminium cans", "Billing", 95, "A. Said", D(10, 19), null, "Cost line not billed"),
            J("JOB-2026-00463", "Kilimanjaro Mining Company", "Local load", "30 t cement, Dar → Lusaka", "Closed", 100, "J. Kimaro", D(10, 12), null, cargoType: "Loose cargo", dir: "Export")
        };
        db.Jobs.AddRange(jobs);

        void Leg(string job, string unit, string no, string status, int pct, string who, string summary, string? wh = null) =>
            db.JobLegs.Add(new JobLeg { JobId = job, UnitCode = unit, Number = no, Status = status, ProgressPct = pct, OwnerName = who, Summary = summary, LocationId = wh is null ? null : loc[wh] });
        Leg("JOB-2026-00481", "C", "CLR-2026-0912", "Completed", 100, "A. Said", "2 entries released");
        Leg("JOB-2026-00481", "W", "WHR-2026-0377", "In storage", 60, "M. Juma", "52 of 86 pallets released", "WH-DAR-01");
        Leg("JOB-2026-00481", "D", "DPL-2026-0218", "2 of 3 delivered", 67, "H. Mushi", "Next drop DSP-2026-1152");
        Leg("JOB-2026-00481", "T", "TRQ-2026-0144", "In transit", 55, "J. Kimaro", "1 truck held at Tunduma");
        Leg("JOB-2026-00483", "C", "CLR-2026-0931", "Documents received", 5, "A. Said", "Entry not yet lodged");
        Leg("JOB-2026-00480", "D", "DPL-2026-0222", "1 of 2 delivered", 70, "H. Mushi", "Courier van T 118 DNR");
        Leg("JOB-2026-00479", "C", "CLR-2026-0920", "Completed", 100, "A. Said", "T1 released 10 Nov");
        Leg("JOB-2026-00479", "T", "TRQ-2026-0187", "In transit", 15, "J. Kimaro", "1 of 2 trucks dispatched");
        Leg("JOB-2026-00478", "C", "CLR-2026-0925", "Completed", 100, "A. Said", "T1 released 09 Nov");
        Leg("JOB-2026-00478", "T", "TRQ-2026-0186", "Planning", 0, "J. Kimaro", "2 trucks to assign");
        Leg("JOB-2026-00476", "C", "CLR-2026-0924", "Completed", 100, "A. Said", "Duty paid on behalf, released");
        Leg("JOB-2026-00476", "W", "WHR-2026-0381", "Completed", 100, "M. Juma", "1,200 bags received and released", "WH-DAR-01");
        Leg("JOB-2026-00476", "D", "DPL-2026-0220", "Out for delivery", 40, "H. Mushi", "3 drops in Mbeya region");
        Leg("JOB-2026-00474", "W", "WHR-2026-0366", "In storage", 50, "M. Juma", "48 pallets in stock, 24 expected", "WH-DAR-02");
        Leg("JOB-2026-00472", "C", "CLR-2026-0927", "Documents received", 25, "A. Said", "T1 bond pending");
        Leg("JOB-2026-00472", "T", "TRQ-2026-0189", "Planning", 0, "J. Kimaro", "FM-2026-0310 draft");
        Leg("JOB-2026-00468", "W", "WHR-2026-0352", "In storage", 45, "M. Juma", "78 of 140 pallets in stock", "WH-DAR-01");
        Leg("JOB-2026-00468", "D", "DPL-2026-0219", "Picking", 30, "H. Mushi", "26 pallets for 4 stores");
        Leg("JOB-2026-00465", "C", "CLR-2026-0918", "Completed", 100, "A. Said", "Collected by consignee");
        Leg("JOB-2026-00463", "T", "TRQ-2026-0131", "Completed", 100, "J. Kimaro", "Delivered Lusaka 17 Oct");

        void Ev(string job, DateOnly d, string unit, string title, string detail, bool done = true) =>
            db.Timeline.Add(new TimelineEvent { JobId = job, Date = d, UnitCode = unit, Title = title, Detail = detail, Done = done });
        Ev("JOB-2026-00481", D(10, 28), "F", "File opened from quotation QT-2026-0312", "Kilimanjaro Mining Company · 5 × 40′ · split: 3 transit to Lusaka, 2 local");
        Ev("JOB-2026-00481", D(11, 2), "C", "Vessel arrived Dar es Salaam (ATA)", "MV Kilwa Star · BL MSKU-DAR-2611042");
        Ev("JOB-2026-00481", D(11, 4), "C", "Entries lodged", "Home consumption 2026-DAR-118402 (2 cont.) · Transit T1 2026-DAR-T-55120 (3 cont.)");
        Ev("JOB-2026-00481", D(11, 6), "C", "Home consumption entry released → hand-over to Warehousing", "Automatic inbound advice to WH-DAR-01");
        Ev("JOB-2026-00481", D(11, 7), "W", "2 × 40′ received and destuffed", "GRN WHR-2026-0377 · 86 pallets · bins A-03 to A-07");
        Ev("JOB-2026-00481", D(11, 7), "C", "Transit entry released → hand-over to Transport", "Truck request TRQ-2026-0144 for 3 × 40′");
        Ev("JOB-2026-00481", D(11, 7), "T", "Filling masters FM-2026-0306 → 0308 approved and disbursed", "Route DSM-LUN-TUN standard per truck · Ops manager S. Massawe · Finance L. Mrema");
        Ev("JOB-2026-00481", D(11, 8), "T", "3 trucks dispatched", "SO-E2E-0008 T 928 E2E · SO-E2E-0009 T 929 E2E · SO-E2E-0010 T 930 E2E");
        Ev("JOB-2026-00481", D(11, 9), "D", "Delivery 1 delivered · POD captured", "DSP-2026-1150 · 16 pallets · Kurasini depot");
        Ev("JOB-2026-00481", D(11, 10), "D", "Delivery 2 delivered · POD captured", "DSP-2026-1151 · 18 pallets · Mikocheni site");
        Ev("JOB-2026-00481", D(11, 10), "T", "T 928 E2E crossed Tunduma → Nakonde", "GPS event · border time 6 h 40 min");
        Ev("JOB-2026-00481", D(11, 11), "T", "T 929 E2E held at Tunduma — missing ZRA entry copy", "Exception raised · owner J. Kimaro");
        Ev("JOB-2026-00481", D(11, 12), "D", "Delivery 3 scheduled", "DSP-2026-1152 · 18 pallets", false);
        Ev("JOB-2026-00481", D(11, 14), "T", "Expected delivery Lusaka (ETA)", "Final POD closes transport leg", false);
        Ev("JOB-2026-00481", D(11, 15), "F", "Consolidated invoice to SAP Business One", "After last POD; storage billed to date", false);
        foreach (var j in jobs.Where(j => j.Id != "JOB-2026-00481"))
            Ev(j.Id, j.OpenedOn, "F", "File opened", $"{cust.First(c => C[c.Name] == j.CustomerId).Name} · {j.Cargo}");
        Ev("JOB-2026-00479", D(11, 10), "C", "Transit entry released → hand-over to Transport", "CLR-2026-0920 · T1 2026-DAR-T-55388");
        Ev("JOB-2026-00479", D(11, 10), "T", "Truck dispatched · SO-2026-0015", "T 903 DEM · E. Mwakyusa");
        Ev("JOB-2026-00476", D(11, 8), "C", "Duty paid on behalf · released", "EXP-2026-0309 · PV-2026-0608");
        Ev("JOB-2026-00465", D(10, 24), "C", "Gated out · collected by consignee", "CLR-2026-0918");
        Ev("JOB-2026-00463", D(10, 17), "T", "Delivered Lusaka · POD captured", "SO-2026-0009");
        Ev("JOB-2026-00463", D(10, 20), "B", "Invoice raised · INV 30377", "Posted to SAP Business One");

        var docType = await db.JobDocumentTypes.ToDictionaryAsync(d => d.Name, d => d.Id);
        void Doc(string job, string type, string reference, string status) =>
            db.JobDocuments.Add(new JobDocument { JobId = job, DocumentTypeId = docType[type], Reference = reference, Status = status });
        Doc("JOB-2026-00481", "Bill of lading", "MSKU-DAR-2611042", "Received");
        Doc("JOB-2026-00481", "Commercial invoice & packing list", "KMC-PO-77120", "Received");
        Doc("JOB-2026-00481", "Home consumption entry", "2026-DAR-118402", "Released");
        Doc("JOB-2026-00481", "Transit entry (T1)", "2026-DAR-T-55120", "Released");
        Doc("JOB-2026-00481", "Port release order", "TPA-RO-4410876", "Received");
        Doc("JOB-2026-00481", "Goods received note", "WHR-2026-0377", "Generated");
        Doc("JOB-2026-00481", "Proof of delivery", "DSP-2026-1150 / 1151", "Signed");
        Doc("JOB-2026-00481", "Waybill", "SO-E2E-0008 / 0009 / 0010", "Generated");
        Doc("JOB-2026-00481", "ZRA entry copy", "T 929 E2E at Tunduma", "Missing");
        Doc("JOB-2026-00481", "Proof of delivery (transit)", "3 trucks to Lusaka", "Pending");
        Doc("JOB-2026-00483", "Bill of lading", "ONEU-5531288", "Received");
        Doc("JOB-2026-00483", "Import permit", "TBS / TFDA", "Missing");
        Doc("JOB-2026-00472", "Transit bond (T1)", "Bond pending with insurer", "Missing");

        var ct = await db.ChargeTypes.ToDictionaryAsync(c => c.Code, c => c.Id);
        void Ch(string job, string unit, string? type, string desc, ChargeKind kind, decimal rev, decimal cost, string status, string? inv = null) =>
            db.Charges.Add(new Charge { JobId = job, UnitCode = unit, ChargeTypeId = type is null ? null : ct[type], Description = desc, Kind = kind, Revenue = rev, Cost = cost, Status = status, InvoiceNo = inv });
        var Rv = ChargeKind.Revenue; var Xd = ChargeKind.Disbursement;

        // Invoices first: billed charges point at them.
        Invoice Inv(string no, DateOnly d, string c, string? sbu, string status, string sap, (string Unit, string Job, string Desc, decimal Amt)[] lines)
        {
            var i = new Invoice { No = no, Date = d, CustomerId = C[c], SbuCode = sbu, Status = status, SapStatus = "Posted", SapDocNo = sap, VatRatePct = 18 };
            i.Lines.AddRange(lines.Select(l => new InvoiceLine { InvoiceNo = no, UnitCode = l.Unit, JobId = l.Job, Description = l.Desc, Amount = l.Amt }));
            return i;
        }
        db.Invoices.AddRange(
            Inv("30377", D(10, 20), "Kilimanjaro Mining Company", "T", "Paid", "A/R 30377", [("T", "JOB-2026-00463", "Freight Dar → Lusaka 30 t", 3400)]),
            Inv("30395", D(10, 31), "Kilimanjaro Mining Company", "C", "Paid", "A/R 30395", [("C", "JOB-2026-00481", "Customs documentation — advance", 250)]),
            Inv("30402", D(11, 5), "Mbeya Agro Supplies", null, "Open", "A/R 30402", [("C", "JOB-2026-00476", "Customs documentation", 250), ("W", "JOB-2026-00476", "Storage booking deposit — 1,200 bags", 150)]));
        await db.SaveChangesAsync();

        Ch("JOB-2026-00481", "C", "CLR-AGENCY", "Agency fee — 2 customs entries", Rv, 1500, 0, "Ready");
        Ch("JOB-2026-00481", "C", "CLR-DOCS", "Customs documentation — advance", Rv, 250, 0, "Billed", "30395");
        Ch("JOB-2026-00481", "C", "CLR-PORT", "Port & shipping line charges (paid on behalf)", Xd, 0, 3850, "Ready");
        Ch("JOB-2026-00481", "W", "WH-DESTUFF", "Destuffing & handling 2 × 40′", Rv, 360, 180, "Ready");
        Ch("JOB-2026-00481", "W", "WH-STORAGE", "Storage 86 pallets, to date", Rv, 465, 0, "Accruing");
        Ch("JOB-2026-00481", "D", "DST-LOCAL", "Local delivery DSP-2026-1150, 1151", Rv, 360, 140, "Ready");
        Ch("JOB-2026-00481", "D", "DST-LOCAL", "Local delivery DSP-2026-1152", Rv, 180, 70, "Accruing");
        Ch("JOB-2026-00481", "T", "TRN-FREIGHT", "Transit freight Dar → Lusaka × 3", Rv, 10200, 0, "Awaiting POD");
        Ch("JOB-2026-00481", "T", "TRN-BORDER", "Border agency & escort × 3", Rv, 450, 630, "Awaiting POD");
        Ch("JOB-2026-00481", "T", null, "Tyre & maintenance allocation × 3", Rv, 0, 1200, "Not billable");
        Ch("JOB-2026-00479", "C", "CLR-AGENCY", "Agency fee — 1 transit entry", Rv, 750, 0, "Ready");
        Ch("JOB-2026-00479", "T", "TRN-FREIGHT", "Transit freight Dar → Lusaka × 2 (20′)", Rv, 5200, 0, "Awaiting POD");
        Ch("JOB-2026-00478", "C", "CLR-AGENCY", "Agency fee — 1 transit entry", Rv, 750, 0, "Ready");
        Ch("JOB-2026-00478", "T", "TRN-FREIGHT", "Transit freight Dar → Kasumbalesa × 2", Rv, 7200, 0, "Awaiting POD");
        Ch("JOB-2026-00476", "C", "CLR-DOCS", "Customs documentation", Rv, 250, 0, "Billed", "30402");
        Ch("JOB-2026-00476", "C", "CLR-AGENCY", "Agency fee — home consumption entry", Rv, 750, 0, "Ready");
        Ch("JOB-2026-00476", "W", "WH-STORAGE", "Storage booking deposit — 1,200 bags", Rv, 150, 0, "Billed", "30402");
        Ch("JOB-2026-00476", "W", "WH-HANDLING", "Handling 1,200 bags in/out", Rv, 480, 160, "Ready");
        Ch("JOB-2026-00476", "D", "DST-LOCAL", "Distribution Mbeya region × 3 drops", Rv, 1350, 520, "Accruing");
        Ch("JOB-2026-00474", "W", "WH-STORAGE", "Storage 48 pallets, to date", Rv, 216, 0, "Accruing");
        Ch("JOB-2026-00468", "W", "WH-STORAGE", "Storage 140 pallets, to date", Rv, 1323, 0, "Accruing");
        Ch("JOB-2026-00468", "W", "WH-HANDLING", "Picking & handling", Rv, 420, 120, "Ready");
        Ch("JOB-2026-00468", "D", "DST-LOCAL", "Store deliveries × 4", Rv, 720, 260, "Accruing");
        Ch("JOB-2026-00465", "C", "CLR-AGENCY", "Agency fee — home consumption entry", Rv, 750, 0, "Ready");
        Ch("JOB-2026-00465", "C", "CLR-PORT", "Port storage (TZS, paid on behalf)", Xd, 0, 285, "Ready");
        Ch("JOB-2026-00480", "D", "DST-COURIER", "Courier deliveries × 12 parcels", Rv, 240, 45, "Accruing");
        Ch("JOB-2026-00463", "T", "TRN-FREIGHT", "Freight Dar → Lusaka 30 t", Rv, 3400, 0, "Billed", "30377");

        void Ho(string unit, string job, string from, string title, string note, string state, DateTimeOffset at) =>
            db.Handoffs.Add(new Handoff { UnitCode = unit, JobId = job, FromUnitCode = from, Title = title, Note = note, State = state, CreatedAt = at, AcceptedAt = state == "Waiting" ? null : at.AddHours(1), AcceptedBy = state == "Waiting" ? null : "M. Juma" });
        Ho("W", "JOB-2026-00481", "C", "Receive 2 × 40′ into WH-DAR-01", "Released from customs 06 Nov · home consumption entry", "Done", T(11, 6, 10, 0));
        Ho("W", "JOB-2026-00476", "C", "Receive 1,200 bags fertiliser", "Release order issued 10 Nov · 1 × 40′ + 1 × 20′", "Waiting", T(11, 10, 11, 0));
        Ho("D", "JOB-2026-00481", "W", "Deliver 18 pallets to Kurasini depot", "Warehouse release WRL-2026-0611 · due 12 Nov", "Waiting", T(11, 11, 8, 0));
        Ho("D", "JOB-2026-00468", "W", "Deliver 26 pallets to 4 Bahari stores", "Picking complete · due 11 Nov", "Waiting", T(11, 10, 16, 0));
        Ho("T", "JOB-2026-00479", "C", "Assign truck — Dar → Lusaka", "T1 released 10 Nov · 2 × 20′ · 24 t", "Waiting", T(11, 10, 15, 0));
        Ho("T", "JOB-2026-00472", "C", "Plan 3 trucks — Dar → Lusaka", "Expected release 13 Nov · plan only", "Waiting", T(11, 9, 9, 0));
        Ho("C", "JOB-2026-00483", "F", "Lodge entry — clearing-only file", "Customer collects at port · permit pending", "Waiting", T(11, 10, 12, 0));
        Ho("B", "JOB-2026-00465", "C", "Raise invoice — 1 cost line unbilled", "Port storage TZS cost has no revenue line", "Waiting", T(11, 9, 14, 0));

        void Clr(string id, string job, string? entry, string type, string cont, int stage, string? next) =>
            db.ClearingEntries.Add(new ClearingEntry { Id = id, JobId = job, EntryNo = entry, EntryTypeCode = type, Containers = cont, Stage = stage, NextUnitCode = next, HandedOver = stage >= ClearingEntry.ReleasedStage });
        Clr("CLR-2026-0912", "JOB-2026-00481", "2026-DAR-118402", "HC", "2 × 40′", 5, "W");
        Clr("CLR-2026-0913", "JOB-2026-00481", "2026-DAR-T-55120", "T1", "3 × 40′", 5, "T");
        Clr("CLR-2026-0920", "JOB-2026-00479", "2026-DAR-T-55388", "T1", "2 × 20′", 5, "T");
        Clr("CLR-2026-0924", "JOB-2026-00476", "2026-DAR-120117", "HC", "1 × 40′ + 1 × 20′", 4, "W");
        Clr("CLR-2026-0925", "JOB-2026-00478", "2026-DAR-T-55412", "T1", "2 × 40′", 5, "T");
        Clr("CLR-2026-0927", "JOB-2026-00472", "2026-DAR-T-55601", "T1", "3 × 40′", 1, "T");
        Clr("CLR-2026-0918", "JOB-2026-00465", "2026-DAR-119560", "HC", "1 × 20′", 5, null);
        Clr("CLR-2026-0931", "JOB-2026-00483", null, "HC", "1 × 20′", 0, null);
        await db.SaveChangesAsync();

        void Box(string job, string clr, string owner, string serial, string type, string status, DateOnly disch, (DateOnly, string)[] evs, DateOnly? returned = null, string? depot = null)
        {
            var c = new Container { JobId = job, ClearingId = clr, Number = owner + serial + Iso6346.CheckDigit(owner + serial), ContainerTypeCode = type, Status = status, DischargedOn = disch, ReturnedOn = returned, DepotId = depot is null ? null : loc[depot] };
            c.Events.AddRange(evs.Select(e => new ContainerEvent { Date = e.Item1, Text = e.Item2 }));
            db.Containers.Add(c);
        }
        var port = "Discharged at Dar es Salaam port";
        Box("JOB-2026-00481", "CLR-2026-0912", "MSKU", "774131", "42G1", "Empty returned", D(11, 2), [(D(11, 2), port), (D(11, 6), "Gated out of port (released)"), (D(11, 7), "Delivered to warehouse WH-DAR-01 · destuffed"), (D(11, 9), "Empty returned to Kurasini empty depot · EIR 77120")], D(11, 9), "KUR-DEP");
        Box("JOB-2026-00481", "CLR-2026-0912", "MSKU", "774144", "42G1", "Destuffed · awaiting empty return", D(11, 2), [(D(11, 2), port), (D(11, 6), "Gated out of port (released)"), (D(11, 7), "Delivered to warehouse WH-DAR-01 · destuffed")]);
        Box("JOB-2026-00481", "CLR-2026-0913", "MSKU", "774102", "42G1", "On truck · SO-E2E-0008", D(11, 2), [(D(11, 2), port), (D(11, 7), "Gated out of port (released, transit)"), (D(11, 8), "Loaded on T 928 E2E · SO-E2E-0008")]);
        Box("JOB-2026-00481", "CLR-2026-0913", "MSKU", "774115", "42G1", "On truck · SO-E2E-0009", D(11, 2), [(D(11, 2), port), (D(11, 7), "Gated out of port (released, transit)"), (D(11, 8), "Loaded on T 929 E2E · SO-E2E-0009")]);
        Box("JOB-2026-00481", "CLR-2026-0913", "MSKU", "774128", "42G1", "On truck · SO-E2E-0010", D(11, 2), [(D(11, 2), port), (D(11, 7), "Gated out of port (released, transit)"), (D(11, 8), "Loaded on T 930 E2E · SO-E2E-0010")]);
        Box("JOB-2026-00479", "CLR-2026-0920", "COSU", "640218", "22G1", "On truck · SO-2026-0015", D(11, 3), [(D(11, 3), port), (D(11, 10), "Released to Kilimanjaro ICD (KICD)"), (D(11, 10), "ICD charges paid · loaded on T 903 DEM · SO-2026-0015")]);
        Box("JOB-2026-00479", "CLR-2026-0920", "COSU", "640225", "22G1", "Awaiting truck", D(11, 3), [(D(11, 3), port), (D(11, 10), "Released to Kilimanjaro ICD (KICD)"), (D(11, 10), "ICD charges paid · waiting for FM-2026-0311")]);
        Box("JOB-2026-00476", "CLR-2026-0924", "MAEU", "239507", "42G1", "Gated out of port", D(11, 5), [(D(11, 5), port), (D(11, 10), "Gated out of port (released direct)")]);
        Box("JOB-2026-00476", "CLR-2026-0924", "MAEU", "239512", "22G1", "Gated out of port", D(11, 5), [(D(11, 5), port), (D(11, 10), "Gated out of port (released direct)")]);
        Box("JOB-2026-00472", "CLR-2026-0927", "CMDU", "881204", "42G1", "At port", D(11, 6), [(D(11, 6), port)]);
        Box("JOB-2026-00472", "CLR-2026-0927", "CMDU", "881211", "42G1", "At port", D(11, 6), [(D(11, 6), port)]);
        Box("JOB-2026-00472", "CLR-2026-0927", "CMDU", "881226", "42G1", "At port", D(11, 6), [(D(11, 6), port)]);
        Box("JOB-2026-00465", "CLR-2026-0918", "ONEU", "553091", "22G1", "Empty returned", D(10, 20), [(D(10, 20), port), (D(10, 24), "Gated out · collected by consignee"), (D(10, 26), "Empty returned to Ubungo empty depot · EIR 76410")], D(10, 26), "UBG-DEP");
        Box("JOB-2026-00478", "CLR-2026-0925", "MAEU", "239514", "42G1", "Awaiting truck", D(11, 5), [(D(11, 5), port), (D(11, 9), "Gated out of port (released, transit)")]);
        Box("JOB-2026-00478", "CLR-2026-0925", "MAEU", "239521", "42G1", "Awaiting truck", D(11, 5), [(D(11, 5), port), (D(11, 9), "Gated out of port (released, transit)")]);
        Box("JOB-2026-00483", "CLR-2026-0931", "ONEU", "553140", "22G1", "At port", D(11, 9), [(D(11, 9), port)]);

        // ---------- filling masters & trips ----------
        var lunLines = await RouteRules.Lines(db, "DSM-LUN-TUN");
        FillingMaster Fm(string id, string job, string tr, string truck, string trailer, string driver, string status, string? payRef, Dictionary<string, (decimal, string)>? over = null)
        {
            var f = new FillingMaster { Id = id, JobId = job, TruckRequest = tr, TruckReg = truck, TrailerReg = trailer, DriverId = Dr[driver], RouteCode = "DSM-LUN-TUN", Status = status, PayRef = payRef };
            f.Lines.AddRange(lunLines.Select(l =>
            {
                var std = Math.Round(l.Qty * l.Rate, 2);
                var o = over != null && over.TryGetValue(l.CostItemCode, out var v) ? v : ((decimal, string)?)null;
                return new FmLine { FillingMasterId = id, CostItemCode = l.CostItemCode, Qty = l.Qty, Rate = l.Rate, Standard = std, Requested = o?.Item1 ?? std, Reason = o?.Item2 ?? "" };
            }));
            return f;
        }
        db.FillingMasters.AddRange(
            Fm("FM-2026-0311", "JOB-2026-00479", "TR-2026-0187", "T 905 DEM", "T 463 DLB", "J. Nyirenda", FmStatus.Pending, null,
                new() { ["FUEL"] = (1370, "Diesel price review 01 Nov; 20′ pair runs heavier"), ["CONT"] = (180, "Two border crossings in one week") }),
            Fm("FM-2026-0310", "JOB-2026-00472", "TR-2026-0189", "T 932 E2E", "T 455 DLB", "D. Lyimo", FmStatus.Draft, null),
            Fm("FM-2026-0308", "JOB-2026-00481", "TR-2026-0144", "T 930 E2E", "T 451 DLB", "K. Phiri", FmStatus.Converted, "EFT-77120 / FC-5531"),
            Fm("FM-2026-0307", "JOB-2026-00481", "TR-2026-0144", "T 929 E2E", "T 442 DLB", "S. Ngowi", FmStatus.Converted, "EFT-77119 / FC-5530"),
            Fm("FM-2026-0306", "JOB-2026-00481", "TR-2026-0144", "T 928 E2E", "T 441 DLB", "P. Banda", FmStatus.Converted, "EFT-77118 / FC-5529"));
        void Audit(string entity, string id, DateTimeOffset at, string actor, string text) => db.Activity.Add(new ActivityLog { Entity = entity, EntityId = id, At = at, Actor = actor, Text = text });
        Audit("FillingMaster", "FM-2026-0311", T(11, 10, 15, 40), "J. Kimaro (clerk)", "Created from truck request TR-2026-0187; expense lines loaded from route DSM-LUN-TUN v3");
        Audit("FillingMaster", "FM-2026-0311", T(11, 10, 15, 52), "J. Kimaro (clerk)", "Fuel raised to $1,370 and contingency to $180; submitted for approval");
        Audit("FillingMaster", "FM-2026-0310", T(11, 9, 10, 12), "J. Kimaro (clerk)", "Created from hand-over; expense lines loaded from route DSM-LUN-TUN v3");
        foreach (var (id, so) in new[] { ("FM-2026-0306", "SO-E2E-0008"), ("FM-2026-0307", "SO-E2E-0009"), ("FM-2026-0308", "SO-E2E-0010") })
        {
            Audit("FillingMaster", id, T(11, 7, 11, 5), "J. Kimaro (clerk)", "Created from hand-over (T1 released)");
            Audit("FillingMaster", id, T(11, 7, 12, 20), "S. Massawe (ops-manager)", "Approved — no variance");
            Audit("FillingMaster", id, T(11, 7, 14, 2), "L. Mrema (finance)", "Disbursed");
            Audit("FillingMaster", id, T(11, 8, 6, 30), "J. Kimaro (clerk)", $"Converted to shipment order {so}");
        }
        await db.SaveChangesAsync();

        ShipmentOrder So(string id, string job, string? fm, string truck, string driver, int pct, string place, int speed, string eta, string st, int gps) =>
            new() { Id = id, JobId = job, FillingMasterId = fm, TruckReg = truck, DriverId = Dr[driver], RouteCode = "DSM-LUN-TUN", ProgressPct = pct, Place = place, SpeedKmh = speed, Eta = eta, Status = st, GpsKm = gps };
        db.ShipmentOrders.AddRange(
            So("SO-E2E-0008", "JOB-2026-00481", "FM-2026-0306", "T 928 E2E", "P. Banda", 70, "Mpika, Zambia", 64, "13 Nov 16:00", "On route", 1371),
            So("SO-E2E-0010", "JOB-2026-00481", "FM-2026-0308", "T 930 E2E", "K. Phiri", 43, "Mbeya", 71, "14 Nov 10:00", "On route", 846),
            So("SO-E2E-0009", "JOB-2026-00481", "FM-2026-0307", "T 929 E2E", "S. Ngowi", 48, "Tunduma / Nakonde border", 0, "14 Nov 20:00 (+1 day)", "Stopped", 941),
            So("SO-2026-0015", "JOB-2026-00479", null, "T 903 DEM", "E. Mwakyusa", 9, "Near Morogoro", 92, "16 Nov 12:00", "Speeding", 181),
            new ShipmentOrder { Id = "SO-2026-0009", JobId = "JOB-2026-00463", TruckReg = "T 932 E2E", DriverId = Dr["D. Lyimo"], RouteCode = "DSM-LUN-TUN", ProgressPct = 100, Place = "Lusaka", Status = "Delivered", GpsKm = 1950, Eta = "17 Oct", DeliveredAt = T(10, 17, 14, 0), PodSignedBy = "C. Mwale (KMC Lusaka)" });
        await db.SaveChangesAsync();
        void Alert(string sev, string kind, string text, string so, DateTimeOffset at) =>
            db.TrackingAlerts.Add(new TrackingAlert { Severity = sev, Kind = kind, Text = text, ShipmentOrderId = so, At = at });
        Alert("bad", "Extended stop", "T 929 E2E stopped 9 h inside Tunduma border geofence", "SO-E2E-0009", T(11, 11, 5, 10));
        Alert("warn", "Speeding", "T 903 DEM at 92 km/h (limit 80) near Morogoro", "SO-2026-0015", T(11, 11, 13, 48));
        Alert("warn", "Route deviation", "T 930 E2E left corridor 6 km into Mbeya town, 45 min unscheduled stop", "SO-E2E-0010", T(11, 11, 9, 22));
        Alert("info", "Geofence", "T 928 E2E entered Zambia at Nakonde", "SO-E2E-0008", T(11, 10, 18, 5));

        // ---------- expenses ----------
        var et = await db.ExpenseTypes.ToDictionaryAsync(e => e.UnitCode + "|" + e.Name, e => e.Id);
        Expense E(string id, string job, string unit, string type, string payee, decimal amt, string reference, bool rech, string notes, string st, string? pv, string by, DateOnly d) =>
            new() { Id = id, JobId = job, ExpenseTypeId = et[unit + "|" + type], SupplierId = S[payee], Amount = amt, Reference = reference, Rechargeable = rech, Notes = notes, Status = st, PaymentVoucher = pv, RequestedBy = by, Date = d };
        db.Expenses.AddRange(
            E("EXP-2026-0309", "JOB-2026-00476", "C", "Customs duty & taxes", "Tanzania Revenue Authority", 6420, "Assessment 2026-DAR-120117", true, "Duty and VAT on fertiliser · paid on behalf from CLR-2026-0924", ExpStatus.Paid, "PV-2026-0608", "R. Mollel", D(11, 8)),
            E("EXP-2026-0308", "JOB-2026-00468", "W", "Casual labour", "Kurasini casual labour team", 120, "Muster roll 10-11 Nov", false, "Picking 26 pallets for 4 stores", ExpStatus.PendingHead, null, "Warehouse clerk", D(11, 11)),
            E("EXP-2026-0307", "JOB-2026-00479", "C", "Shipping line DO / container deposit", "Bahari Shipping Agencies", 180, "DO fee COSU-6402188", true, "Delivery order for 2 × 20′", ExpStatus.Approved, null, "R. Mollel", D(11, 10)),
            E("EXP-2026-0306", "JOB-2026-00481", "T", "Border clearance fees", "Nakonde clearing agent", 1240, "NCA-2211", false, "Re-lodging ZRA entry copy for T 929 E2E", ExpStatus.PendingFinance, null, "J. Kimaro", D(11, 11)),
            E("EXP-2026-0305", "JOB-2026-00481", "W", "Forklift hire", "Mzizima Equipment Hire", 90, "INV MEH-2210", false, "Destuffing 2 × 40′", ExpStatus.Paid, "PV-2026-0614", "M. Juma", D(11, 7)),
            E("EXP-2026-0303", "JOB-2026-00480", "D", "Fuel top-up", "Kurasini service station", 45, "Receipt 88120", false, "T 118 DNR", ExpStatus.Paid, "PV-2026-0621", "H. Mushi", D(11, 10)),
            E("EXP-2026-0301", "JOB-2026-00481", "C", "Port charges (TPA)", "Tanzania Ports Authority", 3850, "TPA-RO-4410876", true, "Wharfage and handling 5 × 40′ (billed via disbursement line)", ExpStatus.Paid, "PV-2026-0611", "R. Mollel", D(11, 5)));
        Audit("Expense", "EXP-2026-0308", T(11, 11, 8, 15), "Warehouse clerk (clerk)", "Submitted · USD 120.00");
        Audit("Expense", "EXP-2026-0306", T(11, 11, 9, 40), "J. Kimaro (clerk)", "Submitted · USD 1,240.00");
        Audit("Expense", "EXP-2026-0306", T(11, 11, 10, 5), "S. Massawe (unit-head)", "Approved by unit head · over $1,000, sent to Finance");
        Audit("Expense", "EXP-2026-0307", T(11, 10, 16, 30), "A. Said (unit-head)", "Approved by unit head");

        // ---------- workshop ----------
        db.Mechanics.AddRange(new (string, string)[] { ("M. Ally", "Brakes & air"), ("P. Mrisho", "Engine"), ("R. Ngowi", "Electrical"), ("K. Swai", "Tyres"), ("F. Hamisi", "Body & welding"), ("T. Mbwambo", "General") }
            .Select(m => new Mechanic { Name = m.Item1, Speciality = m.Item2 }));
        db.Parts.AddRange(new (string, string, string, int, decimal, int, string)[]
        {
            ("BRK-CH-24", "Brake chamber type 24", "S-01-03", 2, 85, 3, "Mwenge Truck Parts"), ("AIR-RLV", "Air relay valve", "S-01-05", 4, 64, 2, "Mwenge Truck Parts"), ("BRK-LIN", "Brake lining kit (per axle)", "S-01-08", 6, 120, 4, "Mwenge Truck Parts"),
            ("HSE-AIR", "Air hose 1 m", "S-02-01", 15, 12, 6, "Mwenge Truck Parts"), ("BLT-FAN", "Fan belt", "S-02-04", 4, 27, 3, "Mwenge Truck Parts"), ("FLT-OIL", "Oil filter", "S-03-01", 12, 18, 6, "Mwenge Truck Parts"),
            ("FLT-AIR", "Air filter element", "S-03-02", 2, 46, 4, "Mwenge Truck Parts"), ("LMP-H7", "Headlamp bulb H7 24V", "S-04-02", 20, 4, 10, "Mwenge Truck Parts"), ("LMP-IND", "Indicator lamp unit", "S-04-05", 6, 15, 4, "Mwenge Truck Parts"),
            ("WPR-24", "Wiper blade 24\"", "S-05-01", 10, 9, 6, "Mwenge Truck Parts"), ("MIR-GL", "Mirror glass", "S-05-03", 5, 22, 3, "Mwenge Truck Parts"), ("SHK-ABS", "Shock absorber", "S-06-02", 4, 95, 2, "Mwenge Truck Parts"),
            ("TYR-315", "Tyre 315/80R22.5", "T-01", 8, 310, 6, "Africa Tyre Retreaders"), ("TYR-385", "Tyre 385/65R22.5", "T-02", 3, 345, 4, "Africa Tyre Retreaders"), ("TYR-VLV", "Tyre valve & cap", "T-05", 40, 2, 20, "Africa Tyre Retreaders")
        }.Select(p => new Part { Code = p.Item1, Name = p.Item2, Bin = p.Item3, Stock = p.Item4, Cost = p.Item5, Reorder = p.Item6, SupplierId = S[p.Item7] }));
        await db.SaveChangesAsync();
        var mech = await db.Mechanics.ToDictionaryAsync(m => m.Name, m => m.Id);
        var cats = await db.InspectionCategories.ToListAsync();
        var defaultMech = new Dictionary<string, string> { ["Engine & fluids"] = "P. Mrisho", ["Brakes & air system"] = "M. Ally", ["Electrical & lights"] = "R. Ngowi", ["Steering & suspension"] = "P. Mrisho", ["Tyres & wheels"] = "K. Swai", ["Cab & safety"] = "F. Hamisi" };
        foreach (var c in cats.Where(c => defaultMech.ContainsKey(c.Name))) c.DefaultMechanicId = mech[defaultMech[c.Name]];
        var partFor = new Dictionary<string, string> { ["Air leaks / hoses"] = "HSE-AIR", ["Brake chambers & slack adjusters"] = "BRK-CH-24", ["Service brake test"] = "BRK-LIN", ["Fan belt condition"] = "BLT-FAN", ["Headlights"] = "LMP-H7", ["Indicators & hazards"] = "LMP-IND", ["Brake lights"] = "LMP-IND", ["Windscreen & wipers"] = "WPR-24", ["Mirrors"] = "MIR-GL", ["Shock absorbers"] = "SHK-ABS", ["Engine oil level"] = "FLT-OIL", ["Air pressure build-up"] = "AIR-RLV" };
        var inspItems = await db.InspectionItems.ToListAsync();
        foreach (var it in inspItems.Where(i => partFor.ContainsKey(i.Name))) it.DefaultPartCode = partFor[it.Name];
        await db.SaveChangesAsync();
        int Item(string name) => inspItems.First(i => i.Name == name).Id;
        int Cat(string name) => cats.First(c => c.Name == name).Id;

        db.Inspections.AddRange(
            new Inspection { Id = "INS-2026-0223", VehicleReg = "T 932 E2E", Type = "Pre-trip", Date = D(11, 11), OdometerKm = 244310, InspectedBy = "S. Kweka", Status = "Draft" },
            new Inspection { Id = "INS-2026-0222", VehicleReg = "T 934 E2E", Type = "Pre-trip", Date = D(11, 11), OdometerKm = 248800, InspectedBy = "S. Kweka", Status = "Passed" },
            new Inspection { Id = "INS-2026-0221", VehicleReg = "T 933 E2E", Type = "Pre-trip", Date = D(11, 11), OdometerKm = 238410, InspectedBy = "S. Kweka", Status = "Passed" },
            new Inspection
            {
                Id = "INS-2026-0218", VehicleReg = "T 931 E2E", Type = "Post-trip", Date = D(11, 9), OdometerKm = 356900, InspectedBy = "S. Kweka", Status = "Job card opened",
                Defects =
                [
                    new() { InspectionId = "INS-2026-0218", InspectionItemId = Item("Air leaks / hoses"), Note = "Air leak at drive axle 2 hose" },
                    new() { InspectionId = "INS-2026-0218", InspectionItemId = Item("Brake chambers & slack adjusters"), Note = "Brake chamber axle 2 left leaking" },
                    new() { InspectionId = "INS-2026-0218", InspectionItemId = Item("Headlights"), Note = "Left headlamp out" }
                ]
            });
        await db.SaveChangesAsync();
        db.JobCards.AddRange(
            new JobCard
            {
                Id = "JC-2026-0412", VehicleReg = "T 931 E2E", InspectionId = "INS-2026-0218", Source = "Inspection INS-2026-0218", OpenedOn = D(11, 9), OdometerKm = 356900,
                Tasks =
                [
                    new() { JobCardId = "JC-2026-0412", Name = "Replace brake chamber — axle 2 left leaking", CategoryId = Cat("Brakes & air system"), MechanicId = mech["M. Ally"], Status = "In progress", Hours = 2.5m, PartCode = "BRK-CH-24" },
                    new() { JobCardId = "JC-2026-0412", Name = "Replace air hose — leak at drive axle 2", CategoryId = Cat("Brakes & air system"), MechanicId = mech["M. Ally"], Status = "Awaiting parts", PartCode = "HSE-AIR" },
                    new() { JobCardId = "JC-2026-0412", Name = "Replace left headlamp bulb", CategoryId = Cat("Electrical & lights"), MechanicId = mech["R. Ngowi"], Status = "Done", Hours = 0.5m, PartCode = "LMP-H7" }
                ]
            },
            new JobCard
            {
                Id = "JC-2026-0411", VehicleReg = "T 207 DMK", Source = "70,000 km service schedule", OpenedOn = D(11, 8), OdometerKm = 61200, Closed = true, ClosedAt = T(11, 8, 15, 10),
                Tasks = [new() { JobCardId = "JC-2026-0411", Name = "70,000 km service — oil, filters, greasing", CategoryId = Cat("Engine & fluids"), MechanicId = mech["P. Mrisho"], Status = "Done", Hours = 2, PartCode = "FLT-OIL" }]
            },
            new JobCard
            {
                Id = "JC-2026-0410", VehicleReg = "T 929 E2E", Source = "Inspection INS-2026-0214", OpenedOn = D(11, 7), OdometerKm = 388140, Closed = true, ClosedAt = T(11, 7, 13, 30),
                Tasks =
                [
                    new() { JobCardId = "JC-2026-0410", Name = "Replace worn wiper blades", CategoryId = Cat("Cab & safety"), MechanicId = mech["F. Hamisi"], Status = "Done", Hours = 0.3m, PartCode = "WPR-24" },
                    new() { JobCardId = "JC-2026-0410", Name = "Replace cracked mirror glass", CategoryId = Cat("Cab & safety"), MechanicId = mech["F. Hamisi"], Status = "Done", Hours = 0.5m, PartCode = "MIR-GL" }
                ]
            });
        await db.SaveChangesAsync();
        var tasks = await db.JobCardTasks.OrderBy(t => t.Id).ToListAsync();
        int Task(string card, int n) => tasks.Where(t => t.JobCardId == card).ElementAt(n).Id;
        db.SparePartRequests.AddRange(
            new SparePartRequest { Id = "SPR-2026-0142", TaskId = Task("JC-2026-0412", 1), PartCode = "HSE-AIR", Qty = 2, Status = "Pending", RequestedBy = "M. Ally" },
            new SparePartRequest { Id = "SPR-2026-0141", TaskId = Task("JC-2026-0412", 2), PartCode = "LMP-H7", Qty = 1, Status = "Issued", RequestedBy = "R. Ngowi", IssueNo = "SI-2026-0882" },
            new SparePartRequest { Id = "SPR-2026-0140", TaskId = Task("JC-2026-0412", 0), PartCode = "BRK-CH-24", Qty = 1, Status = "Issued", RequestedBy = "M. Ally", IssueNo = "SI-2026-0881" },
            new SparePartRequest { Id = "SPR-2026-0138", TaskId = Task("JC-2026-0411", 0), PartCode = "FLT-OIL", Qty = 2, Status = "Issued", RequestedBy = "P. Mrisho", IssueNo = "SI-2026-0874" },
            new SparePartRequest { Id = "SPR-2026-0136", TaskId = Task("JC-2026-0410", 0), PartCode = "WPR-24", Qty = 2, Status = "Issued", RequestedBy = "F. Hamisi", IssueNo = "SI-2026-0869" },
            new SparePartRequest { Id = "SPR-2026-0137", TaskId = Task("JC-2026-0410", 1), PartCode = "MIR-GL", Qty = 1, Status = "Issued", RequestedBy = "F. Hamisi", IssueNo = "SI-2026-0870" });
        Audit("JobCard", "JC-2026-0412", T(11, 9, 16, 20), "S. Kweka (workshop)", "Opened from inspection INS-2026-0218 · 3 defects");

        // ---------- tyres: truck positions on the horse, trailer positions on its default trailer ----------
        var positions = await db.TyrePositions.OrderBy(p => p.SortOrder).ToListAsync();
        var sizes = await db.TyreSizes.ToDictionaryAsync(s => s.Code);
        // Serials already taken by the store and named tyres below, so generated ones never collide with them.
        var used = new HashSet<string> { "TY-25-4471", "TY-25-3310", "TY-25-3388", "TY-25-2981", "TY-25-2774", "TY-24-1904" };
        for (var k = 1; k <= 8; k++) used.Add($"TY-26-51{k:D2}");
        for (var k = 1; k <= 3; k++) used.Add($"TY-26-52{k:D2}");
        foreach (var v in vehicles.Where(v => v.VehicleTypeCode == "HORSE-6X4" && v.OwnerSupplierId is null))
        {
            var h = v.Reg.Sum(ch => ch);
            for (var i = 0; i < positions.Count; i++)
            {
                var p = positions[i];
                var tread = Math.Round(6 + (h + i * 37) % 40 / 10m, 1);
                var n = 1000 + (h * 7 + i * 131) % 8999;
                var serial = $"TY-{25 + i % 2}-{n:D4}";
                while (used.Contains(serial)) serial = $"TY-{25 + i % 2}-{++n % 9000 + 1000:D4}";
                if (v.Reg == "T 932 E2E" && p.Code == "A2-RO") { serial = "TY-25-4471"; tread = 3.6m; }
                else used.Add(serial);
                var onTrailer = p.AppliesTo == "Trailer";
                db.Tyres.Add(new Tyre
                {
                    Serial = serial, TyreSizeCode = p.TyreSizeCode, Status = "Fitted", VehicleReg = onTrailer ? null : v.Reg, TrailerReg = onTrailer ? v.DefaultTrailerReg : null,
                    PositionCode = p.Code, TreadMm = tread, Km = (int)Math.Round((13 - tread) * 85) * 100, Cost = sizes[p.TyreSizeCode].StandardCost, Retreads = serial[^1] % 3 == 0 ? 1 : 0
                });
            }
        }
        for (var k = 1; k <= 8; k++) db.Tyres.Add(new Tyre { Serial = $"TY-26-51{k:D2}", TyreSizeCode = "315/80R22.5", Status = "In store · new", TreadMm = 16, Cost = 310 });
        for (var k = 1; k <= 3; k++) db.Tyres.Add(new Tyre { Serial = $"TY-26-52{k:D2}", TyreSizeCode = "385/65R22.5", Status = "In store · new", TreadMm = 16, Cost = 345 });
        db.Tyres.AddRange(
            new Tyre { Serial = "TY-25-3310", TyreSizeCode = "315/80R22.5", Status = "In store · retreaded", TreadMm = 12, Km = 96400, Cost = 450, Retreads = 1 },
            new Tyre { Serial = "TY-25-3388", TyreSizeCode = "315/80R22.5", Status = "In store · retreaded", TreadMm = 12, Km = 101200, Cost = 450, Retreads = 1 },
            new Tyre { Serial = "TY-25-2981", TyreSizeCode = "315/80R22.5", Status = "Awaiting retread", TreadMm = 3.2m, Km = 104800, Cost = 310 },
            new Tyre { Serial = "TY-25-2774", TyreSizeCode = "385/65R22.5", Status = "At retreader", TreadMm = 3.8m, Km = 88300, Cost = 345 },
            new Tyre { Serial = "TY-24-1904", TyreSizeCode = "315/80R22.5", Status = "Scrapped", TreadMm = 5.1m, Km = 61200, Cost = 310 });
        Audit("Tyre", "TY-25-2981", T(11, 6, 9, 0), "K. Swai (workshop)", "Removed from T 930 E2E A2-LI at 3.2 mm — worn");
        Audit("Tyre", "TY-25-2774", T(11, 1, 9, 0), "K. Swai (workshop)", "Sent to retreader · RT-0331");
        Audit("Tyre", "TY-24-1904", T(11, 3, 9, 0), "K. Swai (workshop)", "Scrapped · sidewall cut, not repairable");

        // ---------- portal requests ----------
        TransportRequest Pr(string id, string c, string units, string cargo, string from, string to, DateOnly d, int step, string? job, string weight = "", string reference = "", string notes = "")
        {
            var r = new TransportRequest { Id = id, CustomerId = C[c], Cargo = cargo, FromText = from, ToText = to, Date = d, Step = step, JobId = job, Weight = weight, Reference = reference, Notes = notes };
            r.Units.AddRange(units.Select(u => new TransportRequestUnit { RequestId = id, UnitCode = u.ToString() }));
            return r;
        }
        db.TransportRequests.AddRange(
            Pr("PR-2026-0090", "Kilimanjaro Mining Company", "T", "30 t cement bags", "Dar es Salaam", "Lusaka", D(10, 12), 5, "JOB-2026-00463"),
            Pr("PR-2026-0091", "Everdigitio Ltd", "CT", "2 × 20′ IT equipment", "Dar es Salaam port", "Lusaka", D(10, 30), 4, "JOB-2026-00479"),
            Pr("PR-2026-0092", "Kilimanjaro Mining Company", "CT", "1 × 40′ drilling consumables", "Dar es Salaam port", "Lusaka, Zambia", today.AddDays(5), 0, null, "22 t", "MSCU 4471028", "Fragile crates on top, no double stacking"));

        // ---------- number series continue after the sample documents ----------
        var next = new Dictionary<string, int>
        {
            ["JOB"] = 485, ["FM"] = 312, ["TR"] = 190, ["SO"] = 16, ["EXP"] = 310, ["INV"] = 30418, ["PV"] = 622, ["INS"] = 224, ["JC"] = 413, ["SPR"] = 143, ["SI"] = 883,
            ["PR"] = 93, ["LEG-C"] = 932, ["LEG-W"] = 382, ["LEG-D"] = 223, ["LEG-T"] = 190, ["CUST"] = 9, ["SUPP"] = 12
        };
        foreach (var s in await db.Sequences.ToListAsync()) if (next.TryGetValue(s.Name, out var n2)) s.Next = n2;
        await db.SaveChangesAsync();
    }
}
