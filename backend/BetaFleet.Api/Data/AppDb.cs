using BetaFleet.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Route = BetaFleet.Api.Domain.Route;

namespace BetaFleet.Api.Data;

public class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    // ---- master data ----
    public DbSet<BusinessUnit> BusinessUnits => Set<BusinessUnit>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<SystemSetting> Settings => Set<SystemSetting>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<EntryType> EntryTypes => Set<EntryType>();
    public DbSet<ContainerType> ContainerTypes => Set<ContainerType>();
    public DbSet<JobDocumentType> JobDocumentTypes => Set<JobDocumentType>();
    public DbSet<ChargeType> ChargeTypes => Set<ChargeType>();
    public DbSet<ExpenseType> ExpenseTypes => Set<ExpenseType>();
    public DbSet<CostItem> CostItems => Set<CostItem>();
    public DbSet<Route> Routes => Set<Route>();
    public DbSet<RouteCostLine> RouteCostLines => Set<RouteCostLine>();
    public DbSet<RouteStop> RouteStops => Set<RouteStop>();
    public DbSet<VehicleType> VehicleTypes => Set<VehicleType>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Trailer> Trailers => Set<Trailer>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<ComplianceDocType> ComplianceDocTypes => Set<ComplianceDocType>();
    public DbSet<Mechanic> Mechanics => Set<Mechanic>();
    public DbSet<InspectionCategory> InspectionCategories => Set<InspectionCategory>();
    public DbSet<InspectionItem> InspectionItems => Set<InspectionItem>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<TyreSize> TyreSizes => Set<TyreSize>();
    public DbSet<TyrePosition> TyrePositions => Set<TyrePosition>();

    // ---- transactions ----
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<JobLeg> JobLegs => Set<JobLeg>();
    public DbSet<TimelineEvent> Timeline => Set<TimelineEvent>();
    public DbSet<JobDocument> JobDocuments => Set<JobDocument>();
    public DbSet<Charge> Charges => Set<Charge>();
    public DbSet<Handoff> Handoffs => Set<Handoff>();
    public DbSet<ClearingEntry> ClearingEntries => Set<ClearingEntry>();
    public DbSet<Container> Containers => Set<Container>();
    public DbSet<ContainerEvent> ContainerEvents => Set<ContainerEvent>();
    public DbSet<FillingMaster> FillingMasters => Set<FillingMaster>();
    public DbSet<FmLine> FmLines => Set<FmLine>();
    public DbSet<ShipmentOrder> ShipmentOrders => Set<ShipmentOrder>();
    public DbSet<TrackingAlert> TrackingAlerts => Set<TrackingAlert>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<Inspection> Inspections => Set<Inspection>();
    public DbSet<InspectionDefect> InspectionDefects => Set<InspectionDefect>();
    public DbSet<JobCard> JobCards => Set<JobCard>();
    public DbSet<JobCardTask> JobCardTasks => Set<JobCardTask>();
    public DbSet<SparePartRequest> SparePartRequests => Set<SparePartRequest>();
    public DbSet<Tyre> Tyres => Set<Tyre>();
    public DbSet<ComplianceDoc> ComplianceDocs => Set<ComplianceDoc>();
    public DbSet<TransportRequest> TransportRequests => Set<TransportRequest>();
    public DbSet<TransportRequestUnit> TransportRequestUnits => Set<TransportRequestUnit>();
    public DbSet<ActivityLog> Activity => Set<ActivityLog>();
    public DbSet<Sequence> Sequences => Set<Sequence>();
    public DbSet<User> Users => Set<User>();

    protected override void ConfigureConventions(ModelConfigurationBuilder b)
    {
        b.Properties<decimal>().HavePrecision(18, 2);
        b.Properties<string>().HaveMaxLength(400);
    }

    protected override void OnModelCreating(ModelBuilder m)
    {
        // ---------- master data ----------
        m.Entity<BusinessUnit>(e => { e.HasKey(x => x.Code); e.Property(x => x.Code).HasMaxLength(2); });
        m.Entity<Country>(e => { e.HasKey(x => x.Code); e.Property(x => x.Code).HasMaxLength(2); });
        m.Entity<Currency>(e => { e.HasKey(x => x.Code); e.Property(x => x.Code).HasMaxLength(3); e.Property(x => x.RateToBase).HasPrecision(18, 6); });
        m.Entity<Location>(e => { e.HasIndex(x => x.Code).IsUnique(); e.HasOne(x => x.Country).WithMany().HasForeignKey(x => x.CountryCode); });
        m.Entity<SystemSetting>(e => e.HasKey(x => x.Key));
        m.Entity<Customer>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique(); e.HasIndex(x => x.Name).IsUnique();
            e.HasOne(x => x.Country).WithMany().HasForeignKey(x => x.CountryCode);
            e.HasOne(x => x.Currency).WithMany().HasForeignKey(x => x.CurrencyCode);
        });
        m.Entity<Supplier>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique(); e.HasIndex(x => x.Name).IsUnique();
            e.HasOne(x => x.Currency).WithMany().HasForeignKey(x => x.CurrencyCode);
        });
        m.Entity<EntryType>(e => e.HasKey(x => x.Code));
        m.Entity<ContainerType>(e => { e.HasKey(x => x.Code); e.Property(x => x.Teu).HasPrecision(4, 1); });
        m.Entity<JobDocumentType>(e => { e.HasIndex(x => new { x.UnitCode, x.Name }).IsUnique(); e.HasOne(x => x.Unit).WithMany().HasForeignKey(x => x.UnitCode); });
        m.Entity<ChargeType>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.HasOne(x => x.Unit).WithMany().HasForeignKey(x => x.UnitCode);
            e.HasOne(x => x.Currency).WithMany().HasForeignKey(x => x.CurrencyCode);
        });
        m.Entity<ExpenseType>(e => { e.HasIndex(x => new { x.UnitCode, x.Name }).IsUnique(); e.HasOne(x => x.Unit).WithMany().HasForeignKey(x => x.UnitCode); });
        m.Entity<CostItem>(e => e.HasKey(x => x.Code));
        m.Entity<Route>(e =>
        {
            e.HasKey(x => x.Code);
            e.HasOne(x => x.Origin).WithMany().HasForeignKey(x => x.OriginId);
            e.HasOne(x => x.Destination).WithMany().HasForeignKey(x => x.DestinationId);
            e.HasOne(x => x.VehicleType).WithMany().HasForeignKey(x => x.VehicleTypeCode);
            e.HasMany(x => x.CostLines).WithOne().HasForeignKey(x => x.RouteCode).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Stops).WithOne().HasForeignKey(x => x.RouteCode).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<RouteCostLine>(e => { e.HasIndex(x => new { x.RouteCode, x.CostItemCode }).IsUnique(); e.HasOne(x => x.CostItem).WithMany().HasForeignKey(x => x.CostItemCode); e.Property(x => x.Rate).HasPrecision(18, 4); });
        m.Entity<RouteStop>(e => { e.HasIndex(x => new { x.RouteCode, x.Seq }).IsUnique(); e.HasOne(x => x.Location).WithMany().HasForeignKey(x => x.LocationId); e.ToTable(t => t.HasCheckConstraint("CK_RouteStop_Pct", "\"PctOfRoute\" BETWEEN 0 AND 100")); });
        m.Entity<VehicleType>(e => e.HasKey(x => x.Code));
        m.Entity<Vehicle>(e =>
        {
            e.HasKey(x => x.Reg); e.HasIndex(x => x.FleetNo).IsUnique();
            e.HasOne(x => x.VehicleType).WithMany().HasForeignKey(x => x.VehicleTypeCode);
            e.HasOne(x => x.DefaultDriver).WithMany().HasForeignKey(x => x.DefaultDriverId);
            e.HasOne(x => x.DefaultTrailer).WithMany().HasForeignKey(x => x.DefaultTrailerReg);
            e.HasOne(x => x.OwnerSupplier).WithMany().HasForeignKey(x => x.OwnerSupplierId);
        });
        m.Entity<Trailer>(e => { e.HasKey(x => x.Reg); e.HasIndex(x => x.FleetNo).IsUnique(); e.HasOne(x => x.VehicleType).WithMany().HasForeignKey(x => x.VehicleTypeCode); });
        m.Entity<Driver>(e => { e.HasIndex(x => x.Name).IsUnique(); e.HasOne(x => x.EmployerSupplier).WithMany().HasForeignKey(x => x.EmployerSupplierId); });
        m.Entity<ComplianceDocType>(e => e.HasIndex(x => new { x.AppliesTo, x.Name }).IsUnique());
        m.Entity<Mechanic>(e => e.HasIndex(x => x.Name).IsUnique());
        m.Entity<InspectionCategory>(e => { e.HasIndex(x => x.Name).IsUnique(); e.HasOne(x => x.DefaultMechanic).WithMany().HasForeignKey(x => x.DefaultMechanicId); });
        m.Entity<InspectionItem>(e =>
        {
            e.HasIndex(x => new { x.CategoryId, x.Name }).IsUnique();
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
            e.HasOne(x => x.DefaultPart).WithMany().HasForeignKey(x => x.DefaultPartCode);
        });
        m.Entity<Part>(e => { e.HasKey(x => x.Code); e.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId); e.ToTable(t => t.HasCheckConstraint("CK_Part_Stock", "\"Stock\" >= 0")); });
        m.Entity<TyreSize>(e => e.HasKey(x => x.Code));
        m.Entity<TyrePosition>(e => { e.HasKey(x => x.Code); e.HasOne(x => x.TyreSize).WithMany().HasForeignKey(x => x.TyreSizeCode); });

        // ---------- transactions ----------
        m.Entity<Job>(e =>
        {
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            e.HasMany(x => x.Legs).WithOne().HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Timeline).WithOne().HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Documents).WithOne().HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Charges).WithOne().HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.Stage); e.HasIndex(x => x.CustomerId);
            e.ToTable(t => t.HasCheckConstraint("CK_Job_Progress", "\"ProgressPct\" BETWEEN 0 AND 100"));
        });
        m.Entity<JobLeg>(e =>
        {
            e.HasIndex(x => new { x.JobId, x.UnitCode }).IsUnique(); e.HasIndex(x => x.Number).IsUnique();
            e.HasOne(x => x.Unit).WithMany().HasForeignKey(x => x.UnitCode);
            e.HasOne(x => x.Location).WithMany().HasForeignKey(x => x.LocationId);
        });
        m.Entity<TimelineEvent>(e => { e.HasOne<BusinessUnit>().WithMany().HasForeignKey(x => x.UnitCode); e.HasIndex(x => new { x.JobId, x.Date }); });
        m.Entity<JobDocument>(e => e.HasOne(x => x.DocumentType).WithMany().HasForeignKey(x => x.DocumentTypeId));
        m.Entity<Charge>(e =>
        {
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            e.HasOne<BusinessUnit>().WithMany().HasForeignKey(x => x.UnitCode);
            e.HasOne(x => x.ChargeType).WithMany().HasForeignKey(x => x.ChargeTypeId);
            e.HasOne<Currency>().WithMany().HasForeignKey(x => x.CurrencyCode);
            e.HasOne<Invoice>().WithMany().HasForeignKey(x => x.InvoiceNo);
            e.HasIndex(x => new { x.Status, x.InvoiceNo });
        });
        m.Entity<Handoff>(e =>
        {
            e.HasOne<Job>().WithMany().HasForeignKey(x => x.JobId);
            e.HasOne<BusinessUnit>().WithMany().HasForeignKey(x => x.UnitCode);
            e.HasOne<BusinessUnit>().WithMany().HasForeignKey(x => x.FromUnitCode);
            e.HasIndex(x => new { x.UnitCode, x.State });
        });
        m.Entity<ClearingEntry>(e =>
        {
            e.HasOne<Job>().WithMany().HasForeignKey(x => x.JobId);
            e.HasOne(x => x.EntryType).WithMany().HasForeignKey(x => x.EntryTypeCode);
            e.HasOne<BusinessUnit>().WithMany().HasForeignKey(x => x.NextUnitCode);
            e.ToTable(t => t.HasCheckConstraint("CK_Clearing_Stage", "\"Stage\" BETWEEN 0 AND 5"));
        });
        m.Entity<Container>(e =>
        {
            e.HasIndex(x => x.Number).IsUnique();
            e.HasOne<Job>().WithMany().HasForeignKey(x => x.JobId);
            e.HasOne<ClearingEntry>().WithMany().HasForeignKey(x => x.ClearingId);
            e.HasOne(x => x.ContainerType).WithMany().HasForeignKey(x => x.ContainerTypeCode);
            e.HasOne(x => x.Depot).WithMany().HasForeignKey(x => x.DepotId);
            e.HasMany(x => x.Events).WithOne().HasForeignKey(x => x.ContainerId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<FillingMaster>(e =>
        {
            e.HasOne<Job>().WithMany().HasForeignKey(x => x.JobId);
            e.HasOne(x => x.Route).WithMany().HasForeignKey(x => x.RouteCode);
            e.HasOne(x => x.Truck).WithMany().HasForeignKey(x => x.TruckReg);
            e.HasOne(x => x.Trailer).WithMany().HasForeignKey(x => x.TrailerReg);
            e.HasOne(x => x.Driver).WithMany().HasForeignKey(x => x.DriverId);
            e.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.FillingMasterId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<FmLine>(e => { e.HasIndex(x => new { x.FillingMasterId, x.CostItemCode }).IsUnique(); e.HasOne(x => x.CostItem).WithMany().HasForeignKey(x => x.CostItemCode); e.Property(x => x.Rate).HasPrecision(18, 4); });
        m.Entity<ShipmentOrder>(e =>
        {
            e.HasOne<Job>().WithMany().HasForeignKey(x => x.JobId);
            e.HasOne(x => x.FillingMaster).WithOne().HasForeignKey<ShipmentOrder>(x => x.FillingMasterId);
            e.HasOne(x => x.Truck).WithMany().HasForeignKey(x => x.TruckReg);
            e.HasOne(x => x.Driver).WithMany().HasForeignKey(x => x.DriverId);
            e.HasOne(x => x.Route).WithMany().HasForeignKey(x => x.RouteCode);
            e.HasIndex(x => x.DriverId);
        });
        m.Entity<TrackingAlert>(e => e.HasOne(x => x.ShipmentOrder).WithMany().HasForeignKey(x => x.ShipmentOrderId));
        m.Entity<Expense>(e =>
        {
            e.HasOne<Job>().WithMany().HasForeignKey(x => x.JobId);
            e.HasOne(x => x.ExpenseType).WithMany().HasForeignKey(x => x.ExpenseTypeId);
            e.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId);
            e.HasOne<Currency>().WithMany().HasForeignKey(x => x.CurrencyCode);
            e.HasIndex(x => x.Status);
            e.ToTable(t => t.HasCheckConstraint("CK_Expense_Amount", "\"Amount\" > 0"));
        });
        m.Entity<Invoice>(e =>
        {
            e.HasKey(x => x.No);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            e.HasOne<BusinessUnit>().WithMany().HasForeignKey(x => x.SbuCode);
            e.HasOne<Currency>().WithMany().HasForeignKey(x => x.CurrencyCode);
            e.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.InvoiceNo).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<InvoiceLine>(e =>
        {
            e.HasOne<Charge>().WithMany().HasForeignKey(x => x.ChargeId);
            e.HasOne<Job>().WithMany().HasForeignKey(x => x.JobId);
            e.HasOne<BusinessUnit>().WithMany().HasForeignKey(x => x.UnitCode);
        });
        m.Entity<Inspection>(e =>
        {
            e.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleReg);
            e.HasMany(x => x.Defects).WithOne().HasForeignKey(x => x.InspectionId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<InspectionDefect>(e => e.HasOne(x => x.InspectionItem).WithMany().HasForeignKey(x => x.InspectionItemId));
        m.Entity<JobCard>(e =>
        {
            e.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleReg);
            e.HasOne<Inspection>().WithMany().HasForeignKey(x => x.InspectionId);
            e.HasMany(x => x.Tasks).WithOne().HasForeignKey(x => x.JobCardId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.VehicleReg, x.Closed });
        });
        m.Entity<JobCardTask>(e =>
        {
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
            e.HasOne(x => x.Mechanic).WithMany().HasForeignKey(x => x.MechanicId);
            e.HasOne(x => x.Part).WithMany().HasForeignKey(x => x.PartCode);
            e.HasMany(x => x.PartRequests).WithOne(x => x.Task).HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<SparePartRequest>(e => { e.HasOne(x => x.Part).WithMany().HasForeignKey(x => x.PartCode); e.ToTable(t => t.HasCheckConstraint("CK_SPR_Qty", "\"Qty\" > 0")); });
        m.Entity<Tyre>(e =>
        {
            e.HasKey(x => x.Serial);
            e.HasOne(x => x.TyreSize).WithMany().HasForeignKey(x => x.TyreSizeCode);
            e.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleReg);
            e.HasOne(x => x.Trailer).WithMany().HasForeignKey(x => x.TrailerReg);
            e.HasOne(x => x.Position).WithMany().HasForeignKey(x => x.PositionCode);
            // One tyre per wheel position.
            e.HasIndex(x => new { x.VehicleReg, x.PositionCode }).IsUnique().HasFilter("\"VehicleReg\" IS NOT NULL");
            e.HasIndex(x => new { x.TrailerReg, x.PositionCode }).IsUnique().HasFilter("\"TrailerReg\" IS NOT NULL");
            e.ToTable(t => t.HasCheckConstraint("CK_Tyre_OneHolder", "NOT (\"VehicleReg\" IS NOT NULL AND \"TrailerReg\" IS NOT NULL)"));
        });
        m.Entity<ComplianceDoc>(e =>
        {
            e.HasOne(x => x.DocType).WithMany().HasForeignKey(x => x.DocTypeId);
            e.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleReg);
            e.HasOne(x => x.Driver).WithMany().HasForeignKey(x => x.DriverId);
            e.HasIndex(x => new { x.DocTypeId, x.VehicleReg }).IsUnique().HasFilter("\"VehicleReg\" IS NOT NULL");
            e.HasIndex(x => new { x.DocTypeId, x.DriverId }).IsUnique().HasFilter("\"DriverId\" IS NOT NULL");
            e.ToTable(t => t.HasCheckConstraint("CK_Compliance_OneSubject", "(\"VehicleReg\" IS NULL) <> (\"DriverId\" IS NULL)"));
        });
        m.Entity<TransportRequest>(e =>
        {
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            e.HasOne<Job>().WithMany().HasForeignKey(x => x.JobId);
            e.HasMany(x => x.Units).WithOne().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<TransportRequestUnit>(e => { e.HasKey(x => new { x.RequestId, x.UnitCode }); e.HasOne<BusinessUnit>().WithMany().HasForeignKey(x => x.UnitCode); });
        m.Entity<ActivityLog>().HasIndex(x => new { x.Entity, x.EntityId });
        m.Entity<Sequence>().HasKey(x => x.Name);
        m.Entity<User>(e =>
        {
            e.HasIndex(x => x.Username).IsUnique();
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            e.HasOne(x => x.Driver).WithMany().HasForeignKey(x => x.DriverId);
            e.Property(x => x.Username).HasMaxLength(60);
        });

        // Only an aggregate's own child rows cascade with it. Every other reference is Restrict, so master data
        // that is in use cannot be deleted out from under transactions (it is deactivated instead).
        var cascade = new HashSet<(Type Dependent, Type Principal)>
        {
            (typeof(JobLeg), typeof(Job)), (typeof(TimelineEvent), typeof(Job)), (typeof(JobDocument), typeof(Job)), (typeof(Charge), typeof(Job)),
            (typeof(ContainerEvent), typeof(Container)), (typeof(FmLine), typeof(FillingMaster)), (typeof(InvoiceLine), typeof(Invoice)),
            (typeof(InspectionDefect), typeof(Inspection)), (typeof(JobCardTask), typeof(JobCard)), (typeof(SparePartRequest), typeof(JobCardTask)),
            (typeof(TransportRequestUnit), typeof(TransportRequest)), (typeof(RouteCostLine), typeof(Route)), (typeof(RouteStop), typeof(Route))
        };
        foreach (var fk in m.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            fk.DeleteBehavior = cascade.Contains((fk.DeclaringEntityType.ClrType, fk.PrincipalEntityType.ClrType)) ? DeleteBehavior.Cascade : DeleteBehavior.Restrict;
    }
}
