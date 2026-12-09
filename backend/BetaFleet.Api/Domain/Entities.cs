namespace BetaFleet.Api.Domain;

// Transactional records. Every reference to a party, unit, vehicle, type or place is a foreign key to master data.
// Free text is kept only where it is a point-in-time snapshot by design: audit actor names, invoice line descriptions,
// and what a customer typed on a portal request.

/// Unit codes the code relies on. Names, colours and stage labels live in the BusinessUnits table.
public static class Units
{
    public const string Clearing = "C", Warehousing = "W", Distribution = "D", Transit = "T", Billing = "B", File = "F";
    public static readonly string[] Ordered = [Clearing, Warehousing, Distribution, Transit];
}

public class Job
{
    public required string Id { get; set; }          // JOB-2026-00481
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public required string Reference { get; set; }   // BL / AWB / UCR
    public required string Cargo { get; set; }
    [Options("Containerised", "Loose cargo")]
    public string CargoType { get; set; } = "Containerised";
    [Options("Import", "Export", "Transit", "Local")]
    public string Direction { get; set; } = "Import";
    /// Cached from the legs by JobRules.Recompute so lists can filter and sort without joining every leg.
    public string Stage { get; set; } = "Opened";
    public int ProgressPct { get; set; }
    public required string OwnerName { get; set; }   // snapshot of who opened / owns the file
    public DateOnly OpenedOn { get; set; }
    public DateOnly? EtaDate { get; set; }
    public string Alert { get; set; } = "";
    public string? Quotation { get; set; }
    public List<JobLeg> Legs { get; set; } = [];
    public List<TimelineEvent> Timeline { get; set; } = [];
    public List<JobDocument> Documents { get; set; } = [];
    public List<Charge> Charges { get; set; } = [];
}

/// The job ↔ business-unit link: one row per unit the file uses.
public class JobLeg
{
    public int Id { get; set; }
    public required string JobId { get; set; }
    public required string UnitCode { get; set; }
    public BusinessUnit? Unit { get; set; }
    public required string Number { get; set; }
    public string Status { get; set; } = "Not started";
    public int ProgressPct { get; set; }
    public string OwnerName { get; set; } = "";
    public string Summary { get; set; } = "";
    public int? LocationId { get; set; }            // warehouse for a W leg
    public Location? Location { get; set; }
}

public class TimelineEvent
{
    public int Id { get; set; }
    public required string JobId { get; set; }
    public DateOnly Date { get; set; }
    public required string UnitCode { get; set; }
    public required string Title { get; set; }
    public string Detail { get; set; } = "";
    public bool Done { get; set; } = true;
}

public class JobDocument
{
    public int Id { get; set; }
    public required string JobId { get; set; }
    public int DocumentTypeId { get; set; }
    public JobDocumentType DocumentType { get; set; } = null!;
    public string Reference { get; set; } = "";
    [Options("Received", "Released", "Generated", "Signed", "Missing", "Pending")]
    public string Status { get; set; } = "Pending";
}

public enum ChargeKind { Revenue, Disbursement }

public class Charge
{
    public int Id { get; set; }
    public required string JobId { get; set; }
    public required string UnitCode { get; set; }
    public int? ChargeTypeId { get; set; }
    public ChargeType? ChargeType { get; set; }
    public required string Description { get; set; }
    public ChargeKind Kind { get; set; }
    public decimal Revenue { get; set; }
    public decimal Cost { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public string Status { get; set; } = "Ready"; // Ready, Accruing, Awaiting POD, Billed, Not billable
    public string? InvoiceNo { get; set; }
}

public class Handoff
{
    public int Id { get; set; }
    public required string UnitCode { get; set; }      // receiving unit (C/W/D/T/B)
    public required string FromUnitCode { get; set; }
    public required string JobId { get; set; }
    public required string Title { get; set; }
    public string Note { get; set; } = "";
    public string State { get; set; } = "Waiting";     // Waiting, Accepted, Done
    public string? AcceptedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? AcceptedAt { get; set; }
}

public class ClearingEntry
{
    public static readonly string[] Stages = ["Documents received", "Lodged", "Assessed", "Duty paid", "Released", "Gated out"];
    public const int ReleasedStage = 4;
    public required string Id { get; set; }            // CLR-2026-0912 (same number as the job's C leg)
    public required string JobId { get; set; }
    public string? EntryNo { get; set; }               // TANSAD number once lodged
    public required string EntryTypeCode { get; set; }
    public EntryType? EntryType { get; set; }
    public required string Containers { get; set; }   // summary as declared, e.g. "3 × 40′"
    public int Stage { get; set; }
    public string? NextUnitCode { get; set; }          // null = customer collects at port
    public bool HandedOver { get; set; }
}

public class Container
{
    public int Id { get; set; }
    public required string JobId { get; set; }
    public required string ClearingId { get; set; }
    public required string Number { get; set; }       // ISO 6346, e.g. MSKU7741310
    public required string ContainerTypeCode { get; set; }
    public ContainerType? ContainerType { get; set; }
    public required string Status { get; set; }
    public DateOnly DischargedOn { get; set; }
    public DateOnly? ReturnedOn { get; set; }
    public int? DepotId { get; set; }
    public Location? Depot { get; set; }
    public List<ContainerEvent> Events { get; set; } = [];
}

public class ContainerEvent
{
    public int Id { get; set; }
    public int ContainerId { get; set; }
    public DateOnly Date { get; set; }
    public required string Text { get; set; }
}

public static class FmStatus
{
    public const string Draft = "Draft", Pending = "Pending approval", Approved = "Approved", Rejected = "Rejected",
        Disbursed = "Disbursed", Converted = "Converted to shipment order";
    public static readonly string[] Flow = [Draft, Pending, Approved, Disbursed, Converted];
}

/// Filling master: the per-truck trip budget copied from the route's standard cost lines.
public class FillingMaster
{
    public required string Id { get; set; }            // FM-2026-0311
    public required string JobId { get; set; }
    public required string TruckRequest { get; set; }
    public string? TruckReg { get; set; }
    public Vehicle? Truck { get; set; }
    public string? TrailerReg { get; set; }
    public Trailer? Trailer { get; set; }
    public int? DriverId { get; set; }
    public Driver? Driver { get; set; }
    public required string RouteCode { get; set; }
    public Route? Route { get; set; }
    public string Status { get; set; } = FmStatus.Draft;
    public string PayMethod { get; set; } = "Fuel card + EFT to driver";
    public string? PayRef { get; set; }
    public string? Comment { get; set; }
    public List<FmLine> Lines { get; set; } = [];
}

public class FmLine
{
    public int Id { get; set; }
    public required string FillingMasterId { get; set; }
    public required string CostItemCode { get; set; }
    public CostItem? CostItem { get; set; }
    public decimal Qty { get; set; }
    public decimal Rate { get; set; }
    public decimal Standard { get; set; }              // qty × rate when created, kept so later rate changes don't rewrite history
    public decimal Requested { get; set; }
    public string Reason { get; set; } = "";
}

public class ShipmentOrder
{
    public required string Id { get; set; }            // SO-E2E-0008
    public required string JobId { get; set; }
    public string? FillingMasterId { get; set; }
    public FillingMaster? FillingMaster { get; set; }
    public required string TruckReg { get; set; }
    public Vehicle? Truck { get; set; }
    public int DriverId { get; set; }
    public Driver? Driver { get; set; }
    public required string RouteCode { get; set; }
    public Route? Route { get; set; }
    public int ProgressPct { get; set; }
    public string Place { get; set; } = "";
    public int SpeedKmh { get; set; }
    public string Eta { get; set; } = "";
    public string Status { get; set; } = "Loading";    // Loading, On route, Stopped, Speeding, Delivered
    public int GpsKm { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public string? PodSignedBy { get; set; }
}

public class TrackingAlert
{
    public int Id { get; set; }
    public required string Severity { get; set; }      // bad, warn, info
    public required string Kind { get; set; }
    public required string Text { get; set; }
    public required string ShipmentOrderId { get; set; }
    public ShipmentOrder? ShipmentOrder { get; set; }
    public DateTimeOffset At { get; set; }
}

public static class ExpStatus
{
    public const string PendingHead = "Pending unit head", PendingFinance = "Pending finance", Approved = "Approved",
        Rejected = "Rejected", Paid = "Paid";
}

/// The unit is not stored: it comes from the expense type.
public class Expense
{
    public required string Id { get; set; }            // EXP-2026-0309
    public required string JobId { get; set; }
    public int ExpenseTypeId { get; set; }
    public ExpenseType ExpenseType { get; set; } = null!;
    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public string Reference { get; set; } = "";
    public bool Rechargeable { get; set; }
    public string Notes { get; set; } = "";
    public string Status { get; set; } = ExpStatus.PendingHead;
    public string? PaymentVoucher { get; set; }
    public required string RequestedBy { get; set; }
    public DateOnly Date { get; set; }
}

public class Invoice
{
    public required string No { get; set; }
    public DateOnly Date { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public string? SbuCode { get; set; }               // null = consolidated across units
    public string CurrencyCode { get; set; } = "USD";
    public decimal VatRatePct { get; set; }            // rate in force when raised
    public string Status { get; set; } = "Open";       // Open, Paid
    public string SapStatus { get; set; } = "Posted";  // the prototype posts to SAP on raise (simulated)
    public string? SapDocNo { get; set; }
    public List<InvoiceLine> Lines { get; set; } = [];
}

/// Invoices are legal documents: each line keeps the description and amount as billed.
public class InvoiceLine
{
    public int Id { get; set; }
    public required string InvoiceNo { get; set; }
    public int? ChargeId { get; set; }
    public required string UnitCode { get; set; }
    public required string JobId { get; set; }
    public required string Description { get; set; }
    public decimal Amount { get; set; }
    public bool IsDisbursement { get; set; }
}

public class Inspection
{
    public required string Id { get; set; }
    public required string VehicleReg { get; set; }
    public Vehicle? Vehicle { get; set; }
    [Options("Pre-trip", "Post-trip")]
    public required string Type { get; set; }
    public DateOnly Date { get; set; }
    public int OdometerKm { get; set; }
    public required string InspectedBy { get; set; }
    public string Status { get; set; } = "Draft";      // Draft, Passed, Job card opened
    public List<InspectionDefect> Defects { get; set; } = [];
}

public class InspectionDefect
{
    public int Id { get; set; }
    public required string InspectionId { get; set; }
    public int InspectionItemId { get; set; }
    public InspectionItem? InspectionItem { get; set; }
    public string Note { get; set; } = "";
}

public class JobCard
{
    public required string Id { get; set; }
    public required string VehicleReg { get; set; }
    public Vehicle? Vehicle { get; set; }
    public string? InspectionId { get; set; }          // null when opened from the service schedule
    public string Source { get; set; } = "";
    public DateOnly OpenedOn { get; set; }
    public int OdometerKm { get; set; }
    public bool Closed { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public List<JobCardTask> Tasks { get; set; } = [];
}

public class JobCardTask
{
    public int Id { get; set; }
    public required string JobCardId { get; set; }
    public required string Name { get; set; }
    public int CategoryId { get; set; }
    public InspectionCategory? Category { get; set; }
    public int? MechanicId { get; set; }
    public Mechanic? Mechanic { get; set; }
    public string Status { get; set; } = "Not started"; // Not started, In progress, Awaiting parts, Done
    public decimal Hours { get; set; }
    public string? PartCode { get; set; }
    public Part? Part { get; set; }
    public List<SparePartRequest> PartRequests { get; set; } = [];
}

public class SparePartRequest
{
    public required string Id { get; set; }
    public int TaskId { get; set; }
    public JobCardTask? Task { get; set; }
    public required string PartCode { get; set; }
    public Part? Part { get; set; }
    public int Qty { get; set; }
    public string Status { get; set; } = "Pending";    // Pending, Issued, Rejected
    public required string RequestedBy { get; set; }
    public string? IssueNo { get; set; }
}

public class Tyre
{
    public required string Serial { get; set; }
    public required string TyreSizeCode { get; set; }
    public TyreSize? TyreSize { get; set; }
    public required string Status { get; set; }        // Fitted, In store · new, In store · retreaded, In store · used, Awaiting retread, At retreader, Scrapped
    public string? VehicleReg { get; set; }            // fitted to a truck …
    public Vehicle? Vehicle { get; set; }
    public string? TrailerReg { get; set; }            // … or to a trailer
    public Trailer? Trailer { get; set; }
    public string? PositionCode { get; set; }
    public TyrePosition? Position { get; set; }
    public decimal TreadMm { get; set; }
    public int Km { get; set; }
    public decimal Cost { get; set; }
    public int Retreads { get; set; }
}

public class ComplianceDoc
{
    public int Id { get; set; }
    public int DocTypeId { get; set; }
    public ComplianceDocType DocType { get; set; } = null!;
    public string? VehicleReg { get; set; }            // exactly one of VehicleReg / DriverId is set (check constraint)
    public Vehicle? Vehicle { get; set; }
    public int? DriverId { get; set; }
    public Driver? Driver { get; set; }
    public DateOnly ExpiresOn { get; set; }
    public string Reference { get; set; } = "";
}

public class TransportRequest
{
    public static readonly string[] Steps = ["Submitted", "Under review", "Approved", "Job file opened", "In transit", "Delivered"];
    public required string Id { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public List<TransportRequestUnit> Units { get; set; } = [];
    public required string Cargo { get; set; }
    public string Weight { get; set; } = "";
    public required string FromText { get; set; }      // as the customer typed it
    public required string ToText { get; set; }
    public DateOnly Date { get; set; }
    public string Reference { get; set; } = "";
    public string Notes { get; set; } = "";
    public int Step { get; set; }
    public string? JobId { get; set; }
}

public class TransportRequestUnit
{
    public required string RequestId { get; set; }
    public required string UnitCode { get; set; }
}

/// Audit trail shared by every module: who did what to which record (a snapshot, never rewritten).
public class ActivityLog
{
    public long Id { get; set; }
    public required string Entity { get; set; }
    public required string EntityId { get; set; }
    public DateTimeOffset At { get; set; }
    public required string Actor { get; set; }
    public required string Text { get; set; }
}

/// Document-number counters (JOB, FM, SO, EXP, INV …) so numbers never collide.
public class Sequence
{
    public required string Name { get; set; }
    public int Next { get; set; }
}
