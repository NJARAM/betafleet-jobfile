namespace BetaFleet.Api.Domain;

/// Allowed values for a short-code text column; the master-data screen shows them as a dropdown and the API rejects others.
[AttributeUsage(AttributeTargets.Property)]
public class OptionsAttribute(params string[] values) : Attribute { public string[] Values { get; } = values; }

/// Set by business processes, not typed on the master-data screen (e.g. a customer's open balance).
[AttributeUsage(AttributeTargets.Property)]
public class SystemManagedAttribute : Attribute;

// ============================================================================================
// Organisation & reference
// ============================================================================================

/// C/W/D/T are the operating units a job file passes through. B (billing) and F (job file desk) receive hand-overs but have no leg.
public class BusinessUnit
{
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string ShortName { get; set; }
    public string? StageName { get; set; }      // what a job's stage reads while this unit's leg is open, e.g. "Customs"
    public string? LegPrefix { get; set; }      // document prefix of the leg number, e.g. CLR
    public string Color { get; set; } = "#3f4e60";
    public int SortOrder { get; set; }
    public bool IsOperational { get; set; }
    public bool Active { get; set; } = true;
}

public class Country
{
    public required string Code { get; set; }   // ISO 3166 alpha-2
    public required string Name { get; set; }
    public bool Active { get; set; } = true;
}

public class Currency
{
    public required string Code { get; set; }   // ISO 4217
    public required string Name { get; set; }
    public string Symbol { get; set; } = "";
    public decimal RateToBase { get; set; } = 1; // units of base currency (USD) per 1 of this currency
    public bool Active { get; set; } = true;
}

public class Location
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    [Options("Port", "ICD", "Warehouse", "Empty depot", "Border", "City", "Customer site")]
    public required string Type { get; set; }
    public required string CountryCode { get; set; }
    public Country? Country { get; set; }
    public bool Active { get; set; } = true;
}

/// Tunable business rules (VAT, approval limits, tolerances) so they change without a release.
public class SystemSetting
{
    public required string Key { get; set; }
    public required string Value { get; set; }
    [Options("Number", "Text", "Boolean")]
    public string DataType { get; set; } = "Number";
    [Options("Finance", "Operations", "Fleet", "Company")]
    public string Category { get; set; } = "Company";
    public string Description { get; set; } = "";
}

// ============================================================================================
// Parties
// ============================================================================================

public class Customer
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public string TaxPin { get; set; } = "";
    public string VatNo { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
    public string? CountryCode { get; set; }
    public Country? Country { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public Currency? Currency { get; set; }
    public int PaymentTermsDays { get; set; } = 30;
    public decimal CreditLimit { get; set; }
    [SystemManaged] public decimal OpenBalance { get; set; }
    public bool Active { get; set; } = true;
}

/// Anyone BetaFleet pays: authorities, shipping lines, labour teams, subcontracted truck owners, parts vendors.
public class Supplier
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    [Options("Government", "Port & terminal", "Shipping line", "Clearing agent", "Labour", "Equipment hire", "Fuel", "Transport subcontractor", "Parts & tyres", "Other")]
    public required string Category { get; set; }
    public string TaxPin { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string CurrencyCode { get; set; } = "USD";
    public Currency? Currency { get; set; }
    public bool Active { get; set; } = true;
}

// ============================================================================================
// Clearing, finance catalogues
// ============================================================================================

public class EntryType
{
    public required string Code { get; set; }   // T1, HC, EX, WB
    public required string Name { get; set; }
    public string Description { get; set; } = "";
    public bool Active { get; set; } = true;
}

public class ContainerType
{
    public required string Code { get; set; }   // ISO 6346 size-type, e.g. 42G1
    public required string Name { get; set; }   // 40′ GP
    public int LengthFt { get; set; }
    public decimal Teu { get; set; }
    public bool Reefer { get; set; }
    public bool Active { get; set; } = true;
}

/// Job document catalogue (bill of lading, entry, POD …): which unit owns it and whether the customer may see it.
public class JobDocumentType
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string UnitCode { get; set; }
    public BusinessUnit? Unit { get; set; }
    public bool CustomerVisible { get; set; } = true;
    public bool Active { get; set; } = true;
}

/// Sales rate card: billable services and pass-through disbursements.
public class ChargeType
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string UnitCode { get; set; }
    public BusinessUnit? Unit { get; set; }
    public string Basis { get; set; } = "per job";
    public decimal DefaultRate { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public Currency? Currency { get; set; }
    public bool IsDisbursement { get; set; }
    public bool VatApplicable { get; set; } = true;
    public string GlAccount { get; set; } = "";
    public bool Active { get; set; } = true;
}

public class ExpenseType
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string UnitCode { get; set; }
    public BusinessUnit? Unit { get; set; }
    public bool DefaultRechargeable { get; set; }
    public string GlAccount { get; set; } = "";
    public bool Active { get; set; } = true;
}

/// Trip-budget line catalogue used by route cost lines and filling masters.
public class CostItem
{
    public required string Code { get; set; }   // FUEL, MIL, TOLL …
    public required string Name { get; set; }
    public string Basis { get; set; } = "";
    public string UnitLabel { get; set; } = "";
    public decimal DefaultRate { get; set; }
    public int SortOrder { get; set; }
    public bool Active { get; set; } = true;
}

// ============================================================================================
// Routes
// ============================================================================================

public class Route
{
    public required string Code { get; set; }
    public required string Name { get; set; }
    public int OriginId { get; set; }
    public Location? Origin { get; set; }
    public int DestinationId { get; set; }
    public Location? Destination { get; set; }
    public string Via { get; set; } = "";
    public int OutKm { get; set; }
    public int ReturnKm { get; set; }
    public int Days { get; set; }
    [Options("Transit", "Cross-border", "Local")]
    public required string RouteType { get; set; }
    public required string VehicleTypeCode { get; set; }
    public VehicleType? VehicleType { get; set; }
    public bool EscortRequired { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly ReviewOn { get; set; }
    public int Version { get; set; } = 1;
    public bool Active { get; set; } = true;
    public List<RouteCostLine> CostLines { get; set; } = [];
    public List<RouteStop> Stops { get; set; } = [];
}

/// Standard quantity × rate per truck for one cost item on one route.
public class RouteCostLine
{
    public int Id { get; set; }
    public required string RouteCode { get; set; }
    public required string CostItemCode { get; set; }
    public CostItem? CostItem { get; set; }
    public decimal Qty { get; set; }
    public decimal Rate { get; set; }
}

/// Check-in points along a route, with how far along the route each one is.
public class RouteStop
{
    public int Id { get; set; }
    public required string RouteCode { get; set; }
    public int Seq { get; set; }
    public int LocationId { get; set; }
    public Location? Location { get; set; }
    public int PctOfRoute { get; set; }
}

// ============================================================================================
// Fleet
// ============================================================================================

public class VehicleType
{
    public required string Code { get; set; }
    public required string Name { get; set; }
    [Options("Horse", "Rigid", "Van", "Trailer")]
    public required string Category { get; set; }
    public bool CrossBorder { get; set; }       // needs cross-border documents such as the COMESA yellow card
    public bool Active { get; set; } = true;
}

public class Vehicle
{
    public required string Reg { get; set; }
    public required string FleetNo { get; set; }
    public required string VehicleTypeCode { get; set; }
    public VehicleType? VehicleType { get; set; }
    [Options("Available", "Assigned", "On trip", "In workshop", "Off road")]
    public string Status { get; set; } = "Available";
    public int? DefaultDriverId { get; set; }
    public Driver? DefaultDriver { get; set; }
    public string? DefaultTrailerReg { get; set; }
    public Trailer? DefaultTrailer { get; set; }
    public int? OdometerKm { get; set; }
    public int? NextServiceKm { get; set; }
    public int? OwnerSupplierId { get; set; }   // set = subcontracted truck owned by this supplier
    public Supplier? OwnerSupplier { get; set; }
    public bool Active { get; set; } = true;
}

public class Trailer
{
    public required string Reg { get; set; }
    public required string FleetNo { get; set; }
    public required string VehicleTypeCode { get; set; }
    public VehicleType? VehicleType { get; set; }
    public bool Active { get; set; } = true;
}

public class Driver
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string Phone { get; set; } = "";
    public string LicenceNo { get; set; } = "";
    public int? EmployerSupplierId { get; set; } // set = subcontractor's driver
    public Supplier? EmployerSupplier { get; set; }
    public string Notes { get; set; } = "";
    public bool Active { get; set; } = true;
}

public class ComplianceDocType
{
    public int Id { get; set; }
    public required string Name { get; set; }
    [Options("Vehicle", "Driver")]
    public required string AppliesTo { get; set; }
    public bool CrossBorderOnly { get; set; }
    public int ReminderDays { get; set; } = 30;
    public bool Active { get; set; } = true;
}

// ============================================================================================
// Workshop & tyres
// ============================================================================================

public class Mechanic
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string Speciality { get; set; } = "";
    public string Phone { get; set; } = "";
    public bool Active { get; set; } = true;
}

/// Inspection checklist sections; also the workshop task categories.
public class InspectionCategory
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int? DefaultMechanicId { get; set; }
    public Mechanic? DefaultMechanic { get; set; }
    public int SortOrder { get; set; }
    public bool Active { get; set; } = true;
}

public class InspectionItem
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public InspectionCategory? Category { get; set; }
    public required string Name { get; set; }
    public string? DefaultPartCode { get; set; }
    public Part? DefaultPart { get; set; }
    public int SortOrder { get; set; }
    public bool Active { get; set; } = true;
}

public class Part
{
    public required string Code { get; set; }
    public required string Name { get; set; }
    public string Bin { get; set; } = "";
    public string UnitOfMeasure { get; set; } = "each";
    public int Stock { get; set; }
    public decimal Cost { get; set; }
    public int Reorder { get; set; }
    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public bool Active { get; set; } = true;
}

public class TyreSize
{
    public required string Code { get; set; }   // 315/80R22.5
    public string Description { get; set; } = "";
    [Options("Steer", "Drive", "Trailer", "All position")]
    public required string Usage { get; set; }
    public decimal StandardCost { get; set; }
    public bool Active { get; set; } = true;
}

public class TyrePosition
{
    public required string Code { get; set; }   // A1-L
    public required string Name { get; set; }
    public int Axle { get; set; }
    [Options("Truck", "Trailer")]
    public required string AppliesTo { get; set; }
    public required string TyreSizeCode { get; set; }
    public TyreSize? TyreSize { get; set; }
    public int SortOrder { get; set; }
}
