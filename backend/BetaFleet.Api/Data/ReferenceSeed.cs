using BetaFleet.Api.Domain;
using BetaFleet.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BetaFleet.Api.Data;

/// Starter master data every install needs, sample data or not. Each table is filled only while it is empty,
/// so anything an administrator has since changed under Master data is never overwritten.
public static class ReferenceSeed
{
    public static async Task RunAsync(AppDb db)
    {
        async Task Fill<T>(DbSet<T> set, IEnumerable<T> rows) where T : class
        {
            if (await set.AnyAsync()) return;
            set.AddRange(rows);
            await db.SaveChangesAsync();
        }

        await Fill(db.BusinessUnits, [
            new BusinessUnit { Code = "C", Name = "Clearing & Forwarding", ShortName = "Clearing", StageName = "Customs", LegPrefix = "CLR", Color = "#2459a6", SortOrder = 1, IsOperational = true },
            new BusinessUnit { Code = "W", Name = "Warehousing", ShortName = "Warehousing", StageName = "Warehouse", LegPrefix = "WHR", Color = "#6a45a8", SortOrder = 2, IsOperational = true },
            new BusinessUnit { Code = "D", Name = "Distribution & Courier", ShortName = "Distribution", StageName = "Distribution", LegPrefix = "DPL", Color = "#0e7468", SortOrder = 3, IsOperational = true },
            new BusinessUnit { Code = "T", Name = "Transit Transport", ShortName = "Transit", StageName = "In transit", LegPrefix = "TRQ", Color = "#b4501a", SortOrder = 4, IsOperational = true },
            new BusinessUnit { Code = "B", Name = "Billing", ShortName = "Billing", Color = "#3f4e60", SortOrder = 8 },
            new BusinessUnit { Code = "F", Name = "Job file desk", ShortName = "File", Color = "#1e4c78", SortOrder = 9 }]);

        await Fill(db.Countries, new (string, string)[] { ("TZ", "Tanzania"), ("ZM", "Zambia"), ("CD", "DR Congo"), ("RW", "Rwanda"), ("BI", "Burundi"), ("MW", "Malawi"), ("UG", "Uganda"), ("KE", "Kenya") }
            .Select(c => new Country { Code = c.Item1, Name = c.Item2 }));

        await Fill(db.Currencies, [
            new Currency { Code = "USD", Name = "US dollar", Symbol = "$", RateToBase = 1 },
            new Currency { Code = "TZS", Name = "Tanzanian shilling", Symbol = "TSh", RateToBase = 0.000390m },
            new Currency { Code = "ZMW", Name = "Zambian kwacha", Symbol = "K", RateToBase = 0.037000m },
            new Currency { Code = "KES", Name = "Kenyan shilling", Symbol = "KSh", RateToBase = 0.007700m }]);

        await Fill(db.Settings, [
            new SystemSetting { Key = AppSettings.CompanyName, Value = "BetaFleet Integrated Logistics", DataType = "Text", Category = "Company", Description = "Shown on documents and the portal" },
            new SystemSetting { Key = AppSettings.BaseCurrency, Value = "USD", DataType = "Text", Category = "Finance", Description = "Currency that rates and reports are kept in" },
            new SystemSetting { Key = AppSettings.VatRatePct, Value = "18", Category = "Finance", Description = "VAT on services (%). Disbursements are passed through without VAT." },
            new SystemSetting { Key = AppSettings.ExpenseFinanceLimit, Value = "1000", Category = "Finance", Description = "Expenses above this amount also need Finance approval" },
            new SystemSetting { Key = AppSettings.FmTolerancePct, Value = "5", Category = "Operations", Description = "Filling-master lines further than this % from standard need a reason" },
            new SystemSetting { Key = AppSettings.ContainerFreeDays, Value = "14", Category = "Operations", Description = "Shipping-line free days before container detention starts" },
            new SystemSetting { Key = AppSettings.TyreMinTreadMm, Value = "4", Category = "Fleet", Description = "Legal minimum tread depth (mm); below it the truck fails its fitness check" },
            new SystemSetting { Key = AppSettings.LabourRate, Value = "15", Category = "Fleet", Description = "Workshop labour cost per hour" },
            new SystemSetting { Key = AppSettings.RetreadCost, Value = "140", Category = "Fleet", Description = "Cost added to a tyre for each retread" },
            new SystemSetting { Key = AppSettings.MaxRetreads, Value = "2", Category = "Fleet", Description = "Retreads allowed per casing before it must be scrapped" },
            new SystemSetting { Key = AppSettings.RetreadTreadMm, Value = "12", Category = "Fleet", Description = "Tread depth of a tyre back from the retreader (mm)" },
            new SystemSetting { Key = AppSettings.SpeedLimitKmh, Value = "80", Category = "Fleet", Description = "GPS speeding alert threshold (km/h)" }]);

        await Fill(db.Locations, new (string Code, string Name, string Type, string Cty)[]
        {
            ("DAR-PORT", "Dar es Salaam port", "Port", "TZ"), ("KICD", "Kilimanjaro ICD (KICD)", "ICD", "TZ"), ("KUR-ICD", "Kurasini ICD", "ICD", "TZ"), ("MBZ-ICD", "Mbezi ICD", "ICD", "TZ"),
            ("KUR-DEP", "Kurasini empty depot", "Empty depot", "TZ"), ("UBG-DEP", "Ubungo empty depot", "Empty depot", "TZ"), ("MBZ-DEP", "Mbezi empty depot", "Empty depot", "TZ"), ("LUN-DEP", "Lusaka empty depot", "Empty depot", "ZM"),
            ("WH-DAR-01", "WH-DAR-01 Kurasini", "Warehouse", "TZ"), ("WH-DAR-02", "WH-DAR-02 Mbezi", "Warehouse", "TZ"), ("WH-DAR-B1", "Bonded WH-DAR-B1", "Warehouse", "TZ"),
            ("TUN", "Tunduma / Nakonde border", "Border", "TZ"), ("RUS", "Rusumo border", "Border", "TZ"), ("KAS", "Kasumbalesa border", "Border", "ZM"), ("MOK", "Mokambo border", "Border", "ZM"),
            ("DAR", "Dar es Salaam", "City", "TZ"), ("MOR", "Morogoro", "City", "TZ"), ("IRI", "Iringa", "City", "TZ"), ("MBY", "Mbeya", "City", "TZ"), ("DOD", "Dodoma", "City", "TZ"),
            ("MPK", "Mpika", "City", "ZM"), ("KAP", "Kapiri Mposhi", "City", "ZM"), ("LUN", "Lusaka", "City", "ZM"), ("KGL", "Kigali", "City", "RW"), ("LUB", "Lubumbashi", "City", "CD")
        }.Select(l => new Location { Code = l.Code, Name = l.Name, Type = l.Type, CountryCode = l.Cty }));

        await Fill(db.EntryTypes, [
            new EntryType { Code = "T1", Name = "Transit (T1)", Description = "Goods in transit to a neighbouring country under bond" },
            new EntryType { Code = "HC", Name = "Home consumption", Description = "Duty-paid import for local use" },
            new EntryType { Code = "EX", Name = "Export", Description = "Goods leaving the country" },
            new EntryType { Code = "WB", Name = "Warehousing (bonded)", Description = "Duty suspended in a bonded warehouse" }]);

        await Fill(db.ContainerTypes, [
            new ContainerType { Code = "22G1", Name = "20′ GP", LengthFt = 20, Teu = 1 },
            new ContainerType { Code = "42G1", Name = "40′ GP", LengthFt = 40, Teu = 2 },
            new ContainerType { Code = "45G1", Name = "40′ HC", LengthFt = 40, Teu = 2 },
            new ContainerType { Code = "22R1", Name = "20′ reefer", LengthFt = 20, Teu = 1, Reefer = true },
            new ContainerType { Code = "45R1", Name = "40′ reefer", LengthFt = 40, Teu = 2, Reefer = true },
            new ContainerType { Code = "22U1", Name = "20′ open top", LengthFt = 20, Teu = 1 }]);

        await Fill(db.JobDocumentTypes, new (string, string, bool)[]
        {
            ("C", "Bill of lading", true), ("C", "Commercial invoice & packing list", true), ("C", "Home consumption entry", true), ("C", "Transit entry (T1)", true),
            ("C", "Port release order", true), ("C", "Import permit", true), ("C", "Transit bond (T1)", false), ("C", "Assessment notice", true), ("C", "Duty receipt", true),
            ("W", "Goods received note", true), ("W", "Warehouse release note", true), ("D", "Proof of delivery", true),
            ("T", "Waybill", true), ("T", "ZRA entry copy", false), ("T", "Proof of delivery (transit)", true)
        }.Select(d => new JobDocumentType { UnitCode = d.Item1, Name = d.Item2, CustomerVisible = d.Item3 }));

        await Fill(db.ChargeTypes, new (string Code, string Name, string Unit, string Basis, decimal Rate, bool Disb)[]
        {
            ("CLR-AGENCY", "Clearing agency fee", "C", "per entry", 750, false), ("CLR-DOCS", "Customs documentation", "C", "per file", 250, false),
            ("CLR-PORT", "Port & shipping line charges (paid on behalf)", "C", "at cost", 0, true), ("CLR-DUTY", "Duty & taxes (paid on behalf)", "C", "at cost", 0, true),
            ("WH-DESTUFF", "Destuffing & handling", "W", "per 40′", 180, false), ("WH-STORAGE", "Storage", "W", "per pallet per day", 0.45m, false), ("WH-HANDLING", "Handling in/out", "W", "per job", 0, false),
            ("DST-LOCAL", "Local delivery Dar es Salaam", "D", "per trip", 180, false), ("DST-COURIER", "Courier delivery", "D", "per parcel", 20, false),
            ("TRN-FREIGHT", "Transit freight", "T", "per 40′", 3400, false), ("TRN-BORDER", "Border agency & escort", "T", "per truck", 150, false),
            ("TRN-WAIT", "Waiting time", "T", "per truck per day", 150, false), ("GEN-DISB", "Other disbursement (paid on behalf)", "F", "at cost", 0, true)
        }.Select(c => new ChargeType { Code = c.Code, Name = c.Name, UnitCode = c.Unit, Basis = c.Basis, DefaultRate = c.Rate, IsDisbursement = c.Disb, VatApplicable = !c.Disb }));

        await Fill(db.ExpenseTypes, new (string Unit, string Name, bool Rech)[]
        {
            ("C", "Customs duty & taxes", true), ("C", "Port charges (TPA)", true), ("C", "Shipping line DO / container deposit", true), ("C", "Container storage at port", true), ("C", "Agency / documentation", false),
            ("W", "Casual labour", false), ("W", "Forklift hire", false), ("W", "Fumigation", true), ("W", "Packing materials", false),
            ("D", "Fuel top-up", false), ("D", "Driver allowance", false), ("D", "Parking & tolls", false), ("D", "Courier subcontractor", false),
            ("T", "Border clearance fees", false), ("T", "Road permits / carbon tax", false), ("T", "Weighbridge / police fines", false), ("T", "On-road repair", false), ("T", "Extra fuel", false), ("T", "Escort fees", false)
        }.Select(e => new ExpenseType { UnitCode = e.Unit, Name = e.Name, DefaultRechargeable = e.Rech }));

        await Fill(db.CostItems, new (string Code, string Name, string Basis, string Unit, decimal Rate)[]
        {
            ("MIL", "Mileage allowance", "Per km, outbound", "km", 0.12m), ("RET", "Return mileage", "Per km, return leg", "km", 0.08m),
            ("FUEL", "Fuel allocation", "Litres = km ÷ 2.0 km/l", "l", 1.35m), ("TOLL", "Toll fees", "Fixed per route", "", 0),
            ("BORD", "Border / clearing fees", "Fixed per crossing", "crossings", 105), ("SUB", "Driver subsistence", "Per day of transit", "days", 30),
            ("WB", "Weighbridge fees", "Fixed per route", "", 40), ("PARK", "Parking / yard fees", "Per stop", "stops", 10),
            ("ESC", "Escort fees", "Fixed per route, where mandatory", "", 250), ("INS", "Cargo insurance", "0.15% of cargo value", "", 180),
            ("CONT", "Contingency", "Fixed allowance (cap)", "", 100)
        }.Select((c, i) => new CostItem { Code = c.Code, Name = c.Name, Basis = c.Basis, UnitLabel = c.Unit, DefaultRate = c.Rate, SortOrder = i + 1 }));

        await Fill(db.VehicleTypes, [
            new VehicleType { Code = "HORSE-6X4", Name = "Horse 6×4", Category = "Horse", CrossBorder = true },
            new VehicleType { Code = "HORSE-4X2", Name = "Horse 4×2", Category = "Horse", CrossBorder = true },
            new VehicleType { Code = "RIGID-10T", Name = "Rigid 10 t", Category = "Rigid" },
            new VehicleType { Code = "RIGID-7T", Name = "Rigid 7 t", Category = "Rigid" },
            new VehicleType { Code = "VAN-1.5T", Name = "Van 1.5 t (courier)", Category = "Van" },
            new VehicleType { Code = "TRL-SKEL-40", Name = "40′ skeletal trailer, 3-axle", Category = "Trailer", CrossBorder = true },
            new VehicleType { Code = "TRL-FLAT", Name = "Flatbed trailer, 3-axle", Category = "Trailer", CrossBorder = true }]);

        await Fill(db.ComplianceDocTypes, [
            new ComplianceDocType { Name = "Road licence", AppliesTo = "Vehicle" }, new ComplianceDocType { Name = "Insurance", AppliesTo = "Vehicle" },
            new ComplianceDocType { Name = "COMESA yellow card", AppliesTo = "Vehicle", CrossBorderOnly = true }, new ComplianceDocType { Name = "LATRA transport licence", AppliesTo = "Vehicle" },
            new ComplianceDocType { Name = "Inspection certificate", AppliesTo = "Vehicle" }, new ComplianceDocType { Name = "Speed governor cert", AppliesTo = "Vehicle" },
            new ComplianceDocType { Name = "Driving licence (Class E)", AppliesTo = "Driver" }, new ComplianceDocType { Name = "Passport", AppliesTo = "Driver" },
            new ComplianceDocType { Name = "Medical certificate", AppliesTo = "Driver" }, new ComplianceDocType { Name = "Defensive driving cert", AppliesTo = "Driver" }]);

        if (!await db.InspectionCategories.AnyAsync())
        {
            (string Cat, string[] Items)[] checklist =
            [
                ("Engine & fluids", ["Engine oil level", "Coolant level", "Fan belt condition"]),
                ("Brakes & air system", ["Air pressure build-up", "Air leaks / hoses", "Brake chambers & slack adjusters", "Service brake test"]),
                ("Electrical & lights", ["Headlights", "Indicators & hazards", "Brake lights"]),
                ("Steering & suspension", ["Steering play", "Shock absorbers"]),
                ("Tyres & wheels", ["Wheel nuts", "Tyre condition & pressure"]),
                ("Cab & safety", ["Windscreen & wipers", "Mirrors", "Fire extinguisher", "Seat belts"])
            ];
            for (var i = 0; i < checklist.Length; i++)
            {
                var cat = new InspectionCategory { Name = checklist[i].Cat, SortOrder = i + 1 };
                db.InspectionCategories.Add(cat);
                await db.SaveChangesAsync();
                db.InspectionItems.AddRange(checklist[i].Items.Select((n, k) => new InspectionItem { CategoryId = cat.Id, Name = n, SortOrder = k + 1 }));
            }
            await db.SaveChangesAsync();
        }

        await Fill(db.TyreSizes, [
            new TyreSize { Code = "385/65R22.5", Description = "Steer, highway", Usage = "Steer", StandardCost = 345 },
            new TyreSize { Code = "315/80R22.5", Description = "Drive / trailer, mixed service", Usage = "Drive", StandardCost = 310 }]);

        await Fill(db.TyrePositions, new (string Code, string Name, int Axle, string On)[]
        {
            ("A1-L", "Steer left", 1, "Truck"), ("A1-R", "Steer right", 1, "Truck"),
            ("A2-LO", "Drive 1 left outer", 2, "Truck"), ("A2-LI", "Drive 1 left inner", 2, "Truck"), ("A2-RI", "Drive 1 right inner", 2, "Truck"), ("A2-RO", "Drive 1 right outer", 2, "Truck"),
            ("A3-LO", "Drive 2 left outer", 3, "Truck"), ("A3-LI", "Drive 2 left inner", 3, "Truck"), ("A3-RI", "Drive 2 right inner", 3, "Truck"), ("A3-RO", "Drive 2 right outer", 3, "Truck"),
            ("T1-L", "Trailer axle 1 left", 1, "Trailer"), ("T1-R", "Trailer axle 1 right", 1, "Trailer"), ("T2-L", "Trailer axle 2 left", 2, "Trailer"),
            ("T2-R", "Trailer axle 2 right", 2, "Trailer"), ("T3-L", "Trailer axle 3 left", 3, "Trailer"), ("T3-R", "Trailer axle 3 right", 3, "Trailer")
        }.Select((p, i) => new TyrePosition { Code = p.Code, Name = p.Name, Axle = p.Axle, AppliesTo = p.On, TyreSizeCode = p.Code.StartsWith("A1") ? "385/65R22.5" : "315/80R22.5", SortOrder = i + 1 }));

        // Every document series starts at 1 on a fresh install; the sample seed moves them past its own numbers.
        var series = new[] { "JOB", "FM", "TR", "SO", "EXP", "INV", "PV", "INS", "JC", "SPR", "SI", "PR", "LEG-C", "LEG-W", "LEG-D", "LEG-T", "CUST", "SUPP" };
        foreach (var s in series.Where(s => !db.Sequences.Any(x => x.Name == s))) db.Sequences.Add(new Sequence { Name = s, Next = 1 });
        await db.SaveChangesAsync();
    }
}
