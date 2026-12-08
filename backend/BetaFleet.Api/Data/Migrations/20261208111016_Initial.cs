using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BetaFleet.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261208111016_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Activity",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Entity = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                EntityId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Actor = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Text = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Activity", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "BusinessUnits",
            columns: table => new
            {
                Code = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                ShortName = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                StageName = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                LegPrefix = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                Color = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                SortOrder = table.Column<int>(type: "integer", nullable: false),
                IsOperational = table.Column<bool>(type: "boolean", nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BusinessUnits", x => x.Code);
            });

        migrationBuilder.CreateTable(
            name: "ComplianceDocTypes",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                AppliesTo = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                CrossBorderOnly = table.Column<bool>(type: "boolean", nullable: false),
                ReminderDays = table.Column<int>(type: "integer", nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ComplianceDocTypes", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ContainerTypes",
            columns: table => new
            {
                Code = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                LengthFt = table.Column<int>(type: "integer", nullable: false),
                Teu = table.Column<decimal>(type: "numeric(4,1)", precision: 4, scale: 1, nullable: false),
                Reefer = table.Column<bool>(type: "boolean", nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ContainerTypes", x => x.Code);
            });

        migrationBuilder.CreateTable(
            name: "CostItems",
            columns: table => new
            {
                Code = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Basis = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                UnitLabel = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                DefaultRate = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                SortOrder = table.Column<int>(type: "integer", nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CostItems", x => x.Code);
            });

        migrationBuilder.CreateTable(
            name: "Countries",
            columns: table => new
            {
                Code = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Countries", x => x.Code);
            });

        migrationBuilder.CreateTable(
            name: "Currencies",
            columns: table => new
            {
                Code = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Symbol = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                RateToBase = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Currencies", x => x.Code);
            });

        migrationBuilder.CreateTable(
            name: "EntryTypes",
            columns: table => new
            {
                Code = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Description = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EntryTypes", x => x.Code);
            });

        migrationBuilder.CreateTable(
            name: "Mechanics",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Speciality = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Phone = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Mechanics", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Sequences",
            columns: table => new
            {
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Next = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Sequences", x => x.Name);
            });

        migrationBuilder.CreateTable(
            name: "Settings",
            columns: table => new
            {
                Key = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Value = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                DataType = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Category = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Description = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Settings", x => x.Key);
            });

        migrationBuilder.CreateTable(
            name: "TyreSizes",
            columns: table => new
            {
                Code = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Description = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Usage = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                StandardCost = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TyreSizes", x => x.Code);
            });

        migrationBuilder.CreateTable(
            name: "VehicleTypes",
            columns: table => new
            {
                Code = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Category = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                CrossBorder = table.Column<bool>(type: "boolean", nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_VehicleTypes", x => x.Code);
            });

        migrationBuilder.CreateTable(
            name: "ExpenseTypes",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                UnitCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                DefaultRechargeable = table.Column<bool>(type: "boolean", nullable: false),
                GlAccount = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExpenseTypes", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExpenseTypes_BusinessUnits_UnitCode",
                    column: x => x.UnitCode,
                    principalTable: "BusinessUnits",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "JobDocumentTypes",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                UnitCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                CustomerVisible = table.Column<bool>(type: "boolean", nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobDocumentTypes", x => x.Id);
                table.ForeignKey(
                    name: "FK_JobDocumentTypes_BusinessUnits_UnitCode",
                    column: x => x.UnitCode,
                    principalTable: "BusinessUnits",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Locations",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Code = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Type = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                CountryCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Locations", x => x.Id);
                table.ForeignKey(
                    name: "FK_Locations_Countries_CountryCode",
                    column: x => x.CountryCode,
                    principalTable: "Countries",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ChargeTypes",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Code = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                UnitCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Basis = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                DefaultRate = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                CurrencyCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                IsDisbursement = table.Column<bool>(type: "boolean", nullable: false),
                VatApplicable = table.Column<bool>(type: "boolean", nullable: false),
                GlAccount = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ChargeTypes", x => x.Id);
                table.ForeignKey(
                    name: "FK_ChargeTypes_BusinessUnits_UnitCode",
                    column: x => x.UnitCode,
                    principalTable: "BusinessUnits",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ChargeTypes_Currencies_CurrencyCode",
                    column: x => x.CurrencyCode,
                    principalTable: "Currencies",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Customers",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Code = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                TaxPin = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                VatNo = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Email = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Phone = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Address = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                CountryCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                CurrencyCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                PaymentTermsDays = table.Column<int>(type: "integer", nullable: false),
                CreditLimit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                OpenBalance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Customers", x => x.Id);
                table.ForeignKey(
                    name: "FK_Customers_Countries_CountryCode",
                    column: x => x.CountryCode,
                    principalTable: "Countries",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Customers_Currencies_CurrencyCode",
                    column: x => x.CurrencyCode,
                    principalTable: "Currencies",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Suppliers",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Code = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Category = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                TaxPin = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Phone = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Email = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                CurrencyCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Suppliers", x => x.Id);
                table.ForeignKey(
                    name: "FK_Suppliers_Currencies_CurrencyCode",
                    column: x => x.CurrencyCode,
                    principalTable: "Currencies",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "InspectionCategories",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                DefaultMechanicId = table.Column<int>(type: "integer", nullable: true),
                SortOrder = table.Column<int>(type: "integer", nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InspectionCategories", x => x.Id);
                table.ForeignKey(
                    name: "FK_InspectionCategories_Mechanics_DefaultMechanicId",
                    column: x => x.DefaultMechanicId,
                    principalTable: "Mechanics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "TyrePositions",
            columns: table => new
            {
                Code = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Axle = table.Column<int>(type: "integer", nullable: false),
                AppliesTo = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                TyreSizeCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                SortOrder = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TyrePositions", x => x.Code);
                table.ForeignKey(
                    name: "FK_TyrePositions_TyreSizes_TyreSizeCode",
                    column: x => x.TyreSizeCode,
                    principalTable: "TyreSizes",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Trailers",
            columns: table => new
            {
                Reg = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                FleetNo = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                VehicleTypeCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Trailers", x => x.Reg);
                table.ForeignKey(
                    name: "FK_Trailers_VehicleTypes_VehicleTypeCode",
                    column: x => x.VehicleTypeCode,
                    principalTable: "VehicleTypes",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Routes",
            columns: table => new
            {
                Code = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                OriginId = table.Column<int>(type: "integer", nullable: false),
                DestinationId = table.Column<int>(type: "integer", nullable: false),
                Via = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                OutKm = table.Column<int>(type: "integer", nullable: false),
                ReturnKm = table.Column<int>(type: "integer", nullable: false),
                Days = table.Column<int>(type: "integer", nullable: false),
                RouteType = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                VehicleTypeCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                EscortRequired = table.Column<bool>(type: "boolean", nullable: false),
                EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                ReviewOn = table.Column<DateOnly>(type: "date", nullable: false),
                Version = table.Column<int>(type: "integer", nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Routes", x => x.Code);
                table.ForeignKey(
                    name: "FK_Routes_Locations_DestinationId",
                    column: x => x.DestinationId,
                    principalTable: "Locations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Routes_Locations_OriginId",
                    column: x => x.OriginId,
                    principalTable: "Locations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Routes_VehicleTypes_VehicleTypeCode",
                    column: x => x.VehicleTypeCode,
                    principalTable: "VehicleTypes",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Invoices",
            columns: table => new
            {
                No = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                CustomerId = table.Column<int>(type: "integer", nullable: false),
                SbuCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                CurrencyCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                VatRatePct = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Status = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                SapStatus = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                SapDocNo = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Invoices", x => x.No);
                table.ForeignKey(
                    name: "FK_Invoices_BusinessUnits_SbuCode",
                    column: x => x.SbuCode,
                    principalTable: "BusinessUnits",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Invoices_Currencies_CurrencyCode",
                    column: x => x.CurrencyCode,
                    principalTable: "Currencies",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Invoices_Customers_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "Customers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Jobs",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                CustomerId = table.Column<int>(type: "integer", nullable: false),
                Reference = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Cargo = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                CargoType = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Direction = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Stage = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                ProgressPct = table.Column<int>(type: "integer", nullable: false),
                OwnerName = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                OpenedOn = table.Column<DateOnly>(type: "date", nullable: false),
                EtaDate = table.Column<DateOnly>(type: "date", nullable: true),
                Alert = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Quotation = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Jobs", x => x.Id);
                table.CheckConstraint("CK_Job_Progress", "\"ProgressPct\" BETWEEN 0 AND 100");
                table.ForeignKey(
                    name: "FK_Jobs_Customers_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "Customers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Drivers",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Phone = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                LicenceNo = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                EmployerSupplierId = table.Column<int>(type: "integer", nullable: true),
                Notes = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Drivers", x => x.Id);
                table.ForeignKey(
                    name: "FK_Drivers_Suppliers_EmployerSupplierId",
                    column: x => x.EmployerSupplierId,
                    principalTable: "Suppliers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Parts",
            columns: table => new
            {
                Code = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Bin = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                UnitOfMeasure = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Stock = table.Column<int>(type: "integer", nullable: false),
                Cost = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Reorder = table.Column<int>(type: "integer", nullable: false),
                SupplierId = table.Column<int>(type: "integer", nullable: true),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Parts", x => x.Code);
                table.CheckConstraint("CK_Part_Stock", "\"Stock\" >= 0");
                table.ForeignKey(
                    name: "FK_Parts_Suppliers_SupplierId",
                    column: x => x.SupplierId,
                    principalTable: "Suppliers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RouteCostLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RouteCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                CostItemCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Qty = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Rate = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RouteCostLines", x => x.Id);
                table.ForeignKey(
                    name: "FK_RouteCostLines_CostItems_CostItemCode",
                    column: x => x.CostItemCode,
                    principalTable: "CostItems",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RouteCostLines_Routes_RouteCode",
                    column: x => x.RouteCode,
                    principalTable: "Routes",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "RouteStops",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RouteCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Seq = table.Column<int>(type: "integer", nullable: false),
                LocationId = table.Column<int>(type: "integer", nullable: false),
                PctOfRoute = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RouteStops", x => x.Id);
                table.CheckConstraint("CK_RouteStop_Pct", "\"PctOfRoute\" BETWEEN 0 AND 100");
                table.ForeignKey(
                    name: "FK_RouteStops_Locations_LocationId",
                    column: x => x.LocationId,
                    principalTable: "Locations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RouteStops_Routes_RouteCode",
                    column: x => x.RouteCode,
                    principalTable: "Routes",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Charges",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                JobId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                UnitCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                ChargeTypeId = table.Column<int>(type: "integer", nullable: true),
                Description = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Revenue = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Cost = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                CurrencyCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Status = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                InvoiceNo = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Charges", x => x.Id);
                table.ForeignKey(
                    name: "FK_Charges_BusinessUnits_UnitCode",
                    column: x => x.UnitCode,
                    principalTable: "BusinessUnits",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Charges_ChargeTypes_ChargeTypeId",
                    column: x => x.ChargeTypeId,
                    principalTable: "ChargeTypes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Charges_Currencies_CurrencyCode",
                    column: x => x.CurrencyCode,
                    principalTable: "Currencies",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Charges_Invoices_InvoiceNo",
                    column: x => x.InvoiceNo,
                    principalTable: "Invoices",
                    principalColumn: "No",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Charges_Jobs_JobId",
                    column: x => x.JobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ClearingEntries",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                JobId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                EntryNo = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                EntryTypeCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Containers = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Stage = table.Column<int>(type: "integer", nullable: false),
                NextUnitCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                HandedOver = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ClearingEntries", x => x.Id);
                table.CheckConstraint("CK_Clearing_Stage", "\"Stage\" BETWEEN 0 AND 5");
                table.ForeignKey(
                    name: "FK_ClearingEntries_BusinessUnits_NextUnitCode",
                    column: x => x.NextUnitCode,
                    principalTable: "BusinessUnits",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ClearingEntries_EntryTypes_EntryTypeCode",
                    column: x => x.EntryTypeCode,
                    principalTable: "EntryTypes",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ClearingEntries_Jobs_JobId",
                    column: x => x.JobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Expenses",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                JobId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                ExpenseTypeId = table.Column<int>(type: "integer", nullable: false),
                SupplierId = table.Column<int>(type: "integer", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                CurrencyCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Reference = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Rechargeable = table.Column<bool>(type: "boolean", nullable: false),
                Notes = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Status = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                PaymentVoucher = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                RequestedBy = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Expenses", x => x.Id);
                table.CheckConstraint("CK_Expense_Amount", "\"Amount\" > 0");
                table.ForeignKey(
                    name: "FK_Expenses_Currencies_CurrencyCode",
                    column: x => x.CurrencyCode,
                    principalTable: "Currencies",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Expenses_ExpenseTypes_ExpenseTypeId",
                    column: x => x.ExpenseTypeId,
                    principalTable: "ExpenseTypes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Expenses_Jobs_JobId",
                    column: x => x.JobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Expenses_Suppliers_SupplierId",
                    column: x => x.SupplierId,
                    principalTable: "Suppliers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Handoffs",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UnitCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                FromUnitCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                JobId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Title = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Note = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                State = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                AcceptedBy = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                AcceptedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Handoffs", x => x.Id);
                table.ForeignKey(
                    name: "FK_Handoffs_BusinessUnits_FromUnitCode",
                    column: x => x.FromUnitCode,
                    principalTable: "BusinessUnits",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Handoffs_BusinessUnits_UnitCode",
                    column: x => x.UnitCode,
                    principalTable: "BusinessUnits",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Handoffs_Jobs_JobId",
                    column: x => x.JobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "JobDocuments",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                JobId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                DocumentTypeId = table.Column<int>(type: "integer", nullable: false),
                Reference = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Status = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobDocuments", x => x.Id);
                table.ForeignKey(
                    name: "FK_JobDocuments_JobDocumentTypes_DocumentTypeId",
                    column: x => x.DocumentTypeId,
                    principalTable: "JobDocumentTypes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_JobDocuments_Jobs_JobId",
                    column: x => x.JobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "JobLegs",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                JobId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                UnitCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Number = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Status = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                ProgressPct = table.Column<int>(type: "integer", nullable: false),
                OwnerName = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Summary = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                LocationId = table.Column<int>(type: "integer", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobLegs", x => x.Id);
                table.ForeignKey(
                    name: "FK_JobLegs_BusinessUnits_UnitCode",
                    column: x => x.UnitCode,
                    principalTable: "BusinessUnits",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_JobLegs_Jobs_JobId",
                    column: x => x.JobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_JobLegs_Locations_LocationId",
                    column: x => x.LocationId,
                    principalTable: "Locations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Timeline",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                JobId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                UnitCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Title = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Detail = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Done = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Timeline", x => x.Id);
                table.ForeignKey(
                    name: "FK_Timeline_BusinessUnits_UnitCode",
                    column: x => x.UnitCode,
                    principalTable: "BusinessUnits",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Timeline_Jobs_JobId",
                    column: x => x.JobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "TransportRequests",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                CustomerId = table.Column<int>(type: "integer", nullable: false),
                Cargo = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Weight = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                FromText = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                ToText = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Reference = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Notes = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Step = table.Column<int>(type: "integer", nullable: false),
                JobId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TransportRequests", x => x.Id);
                table.ForeignKey(
                    name: "FK_TransportRequests_Customers_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "Customers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_TransportRequests_Jobs_JobId",
                    column: x => x.JobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Username = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                DisplayName = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Role = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                PasswordHash = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                CustomerId = table.Column<int>(type: "integer", nullable: true),
                DriverId = table.Column<int>(type: "integer", nullable: true),
                Active = table.Column<bool>(type: "boolean", nullable: false),
                MustChangePassword = table.Column<bool>(type: "boolean", nullable: false),
                FailedLogins = table.Column<int>(type: "integer", nullable: false),
                LockedUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LastLoginAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                TokenVersion = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
                table.ForeignKey(
                    name: "FK_Users_Customers_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "Customers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Users_Drivers_DriverId",
                    column: x => x.DriverId,
                    principalTable: "Drivers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Vehicles",
            columns: table => new
            {
                Reg = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                FleetNo = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                VehicleTypeCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Status = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                DefaultDriverId = table.Column<int>(type: "integer", nullable: true),
                DefaultTrailerReg = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                OdometerKm = table.Column<int>(type: "integer", nullable: true),
                NextServiceKm = table.Column<int>(type: "integer", nullable: true),
                OwnerSupplierId = table.Column<int>(type: "integer", nullable: true),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Vehicles", x => x.Reg);
                table.ForeignKey(
                    name: "FK_Vehicles_Drivers_DefaultDriverId",
                    column: x => x.DefaultDriverId,
                    principalTable: "Drivers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Vehicles_Suppliers_OwnerSupplierId",
                    column: x => x.OwnerSupplierId,
                    principalTable: "Suppliers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Vehicles_Trailers_DefaultTrailerReg",
                    column: x => x.DefaultTrailerReg,
                    principalTable: "Trailers",
                    principalColumn: "Reg",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Vehicles_VehicleTypes_VehicleTypeCode",
                    column: x => x.VehicleTypeCode,
                    principalTable: "VehicleTypes",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "InspectionItems",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CategoryId = table.Column<int>(type: "integer", nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                DefaultPartCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                SortOrder = table.Column<int>(type: "integer", nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InspectionItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_InspectionItems_InspectionCategories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "InspectionCategories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_InspectionItems_Parts_DefaultPartCode",
                    column: x => x.DefaultPartCode,
                    principalTable: "Parts",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "InvoiceLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                InvoiceNo = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                ChargeId = table.Column<int>(type: "integer", nullable: true),
                UnitCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                JobId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Description = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                IsDisbursement = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InvoiceLines", x => x.Id);
                table.ForeignKey(
                    name: "FK_InvoiceLines_BusinessUnits_UnitCode",
                    column: x => x.UnitCode,
                    principalTable: "BusinessUnits",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_InvoiceLines_Charges_ChargeId",
                    column: x => x.ChargeId,
                    principalTable: "Charges",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_InvoiceLines_Invoices_InvoiceNo",
                    column: x => x.InvoiceNo,
                    principalTable: "Invoices",
                    principalColumn: "No",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_InvoiceLines_Jobs_JobId",
                    column: x => x.JobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Containers",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                JobId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                ClearingId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Number = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                ContainerTypeCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Status = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                DischargedOn = table.Column<DateOnly>(type: "date", nullable: false),
                ReturnedOn = table.Column<DateOnly>(type: "date", nullable: true),
                DepotId = table.Column<int>(type: "integer", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Containers", x => x.Id);
                table.ForeignKey(
                    name: "FK_Containers_ClearingEntries_ClearingId",
                    column: x => x.ClearingId,
                    principalTable: "ClearingEntries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Containers_ContainerTypes_ContainerTypeCode",
                    column: x => x.ContainerTypeCode,
                    principalTable: "ContainerTypes",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Containers_Jobs_JobId",
                    column: x => x.JobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Containers_Locations_DepotId",
                    column: x => x.DepotId,
                    principalTable: "Locations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "TransportRequestUnits",
            columns: table => new
            {
                RequestId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                UnitCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TransportRequestUnits", x => new { x.RequestId, x.UnitCode });
                table.ForeignKey(
                    name: "FK_TransportRequestUnits_BusinessUnits_UnitCode",
                    column: x => x.UnitCode,
                    principalTable: "BusinessUnits",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_TransportRequestUnits_TransportRequests_RequestId",
                    column: x => x.RequestId,
                    principalTable: "TransportRequests",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ComplianceDocs",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                DocTypeId = table.Column<int>(type: "integer", nullable: false),
                VehicleReg = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                DriverId = table.Column<int>(type: "integer", nullable: true),
                ExpiresOn = table.Column<DateOnly>(type: "date", nullable: false),
                Reference = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ComplianceDocs", x => x.Id);
                table.CheckConstraint("CK_Compliance_OneSubject", "(\"VehicleReg\" IS NULL) <> (\"DriverId\" IS NULL)");
                table.ForeignKey(
                    name: "FK_ComplianceDocs_ComplianceDocTypes_DocTypeId",
                    column: x => x.DocTypeId,
                    principalTable: "ComplianceDocTypes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ComplianceDocs_Drivers_DriverId",
                    column: x => x.DriverId,
                    principalTable: "Drivers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ComplianceDocs_Vehicles_VehicleReg",
                    column: x => x.VehicleReg,
                    principalTable: "Vehicles",
                    principalColumn: "Reg",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "FillingMasters",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                JobId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                TruckRequest = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                TruckReg = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                TrailerReg = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                DriverId = table.Column<int>(type: "integer", nullable: true),
                RouteCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Status = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                PayMethod = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                PayRef = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                Comment = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FillingMasters", x => x.Id);
                table.ForeignKey(
                    name: "FK_FillingMasters_Drivers_DriverId",
                    column: x => x.DriverId,
                    principalTable: "Drivers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_FillingMasters_Jobs_JobId",
                    column: x => x.JobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_FillingMasters_Routes_RouteCode",
                    column: x => x.RouteCode,
                    principalTable: "Routes",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_FillingMasters_Trailers_TrailerReg",
                    column: x => x.TrailerReg,
                    principalTable: "Trailers",
                    principalColumn: "Reg",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_FillingMasters_Vehicles_TruckReg",
                    column: x => x.TruckReg,
                    principalTable: "Vehicles",
                    principalColumn: "Reg",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Inspections",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                VehicleReg = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Type = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                OdometerKm = table.Column<int>(type: "integer", nullable: false),
                InspectedBy = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Status = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Inspections", x => x.Id);
                table.ForeignKey(
                    name: "FK_Inspections_Vehicles_VehicleReg",
                    column: x => x.VehicleReg,
                    principalTable: "Vehicles",
                    principalColumn: "Reg",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Tyres",
            columns: table => new
            {
                Serial = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                TyreSizeCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Status = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                VehicleReg = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                TrailerReg = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                PositionCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                TreadMm = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Km = table.Column<int>(type: "integer", nullable: false),
                Cost = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Retreads = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tyres", x => x.Serial);
                table.CheckConstraint("CK_Tyre_OneHolder", "NOT (\"VehicleReg\" IS NOT NULL AND \"TrailerReg\" IS NOT NULL)");
                table.ForeignKey(
                    name: "FK_Tyres_Trailers_TrailerReg",
                    column: x => x.TrailerReg,
                    principalTable: "Trailers",
                    principalColumn: "Reg",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Tyres_TyrePositions_PositionCode",
                    column: x => x.PositionCode,
                    principalTable: "TyrePositions",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Tyres_TyreSizes_TyreSizeCode",
                    column: x => x.TyreSizeCode,
                    principalTable: "TyreSizes",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Tyres_Vehicles_VehicleReg",
                    column: x => x.VehicleReg,
                    principalTable: "Vehicles",
                    principalColumn: "Reg",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ContainerEvents",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ContainerId = table.Column<int>(type: "integer", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Text = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ContainerEvents", x => x.Id);
                table.ForeignKey(
                    name: "FK_ContainerEvents_Containers_ContainerId",
                    column: x => x.ContainerId,
                    principalTable: "Containers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "FmLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                FillingMasterId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                CostItemCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Qty = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Rate = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                Standard = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Requested = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Reason = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FmLines", x => x.Id);
                table.ForeignKey(
                    name: "FK_FmLines_CostItems_CostItemCode",
                    column: x => x.CostItemCode,
                    principalTable: "CostItems",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_FmLines_FillingMasters_FillingMasterId",
                    column: x => x.FillingMasterId,
                    principalTable: "FillingMasters",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ShipmentOrders",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                JobId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                FillingMasterId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                TruckReg = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                DriverId = table.Column<int>(type: "integer", nullable: false),
                RouteCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                ProgressPct = table.Column<int>(type: "integer", nullable: false),
                Place = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                SpeedKmh = table.Column<int>(type: "integer", nullable: false),
                Eta = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Status = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                GpsKm = table.Column<int>(type: "integer", nullable: false),
                DeliveredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                PodSignedBy = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ShipmentOrders", x => x.Id);
                table.ForeignKey(
                    name: "FK_ShipmentOrders_Drivers_DriverId",
                    column: x => x.DriverId,
                    principalTable: "Drivers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ShipmentOrders_FillingMasters_FillingMasterId",
                    column: x => x.FillingMasterId,
                    principalTable: "FillingMasters",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ShipmentOrders_Jobs_JobId",
                    column: x => x.JobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ShipmentOrders_Routes_RouteCode",
                    column: x => x.RouteCode,
                    principalTable: "Routes",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ShipmentOrders_Vehicles_TruckReg",
                    column: x => x.TruckReg,
                    principalTable: "Vehicles",
                    principalColumn: "Reg",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "InspectionDefects",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                InspectionId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                InspectionItemId = table.Column<int>(type: "integer", nullable: false),
                Note = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InspectionDefects", x => x.Id);
                table.ForeignKey(
                    name: "FK_InspectionDefects_InspectionItems_InspectionItemId",
                    column: x => x.InspectionItemId,
                    principalTable: "InspectionItems",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_InspectionDefects_Inspections_InspectionId",
                    column: x => x.InspectionId,
                    principalTable: "Inspections",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "JobCards",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                VehicleReg = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                InspectionId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                Source = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                OpenedOn = table.Column<DateOnly>(type: "date", nullable: false),
                OdometerKm = table.Column<int>(type: "integer", nullable: false),
                Closed = table.Column<bool>(type: "boolean", nullable: false),
                ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobCards", x => x.Id);
                table.ForeignKey(
                    name: "FK_JobCards_Inspections_InspectionId",
                    column: x => x.InspectionId,
                    principalTable: "Inspections",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_JobCards_Vehicles_VehicleReg",
                    column: x => x.VehicleReg,
                    principalTable: "Vehicles",
                    principalColumn: "Reg",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "TrackingAlerts",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Severity = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Kind = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Text = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                ShipmentOrderId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TrackingAlerts", x => x.Id);
                table.ForeignKey(
                    name: "FK_TrackingAlerts_ShipmentOrders_ShipmentOrderId",
                    column: x => x.ShipmentOrderId,
                    principalTable: "ShipmentOrders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "JobCardTasks",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                JobCardId = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                CategoryId = table.Column<int>(type: "integer", nullable: false),
                MechanicId = table.Column<int>(type: "integer", nullable: true),
                Status = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Hours = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                PartCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobCardTasks", x => x.Id);
                table.ForeignKey(
                    name: "FK_JobCardTasks_InspectionCategories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "InspectionCategories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_JobCardTasks_JobCards_JobCardId",
                    column: x => x.JobCardId,
                    principalTable: "JobCards",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_JobCardTasks_Mechanics_MechanicId",
                    column: x => x.MechanicId,
                    principalTable: "Mechanics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_JobCardTasks_Parts_PartCode",
                    column: x => x.PartCode,
                    principalTable: "Parts",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "SparePartRequests",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                TaskId = table.Column<int>(type: "integer", nullable: false),
                PartCode = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Qty = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                RequestedBy = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                IssueNo = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SparePartRequests", x => x.Id);
                table.CheckConstraint("CK_SPR_Qty", "\"Qty\" > 0");
                table.ForeignKey(
                    name: "FK_SparePartRequests_JobCardTasks_TaskId",
                    column: x => x.TaskId,
                    principalTable: "JobCardTasks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_SparePartRequests_Parts_PartCode",
                    column: x => x.PartCode,
                    principalTable: "Parts",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Activity_Entity_EntityId",
            table: "Activity",
            columns: new[] { "Entity", "EntityId" });

        migrationBuilder.CreateIndex(
            name: "IX_Charges_ChargeTypeId",
            table: "Charges",
            column: "ChargeTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_Charges_CurrencyCode",
            table: "Charges",
            column: "CurrencyCode");

        migrationBuilder.CreateIndex(
            name: "IX_Charges_InvoiceNo",
            table: "Charges",
            column: "InvoiceNo");

        migrationBuilder.CreateIndex(
            name: "IX_Charges_JobId",
            table: "Charges",
            column: "JobId");

        migrationBuilder.CreateIndex(
            name: "IX_Charges_Status_InvoiceNo",
            table: "Charges",
            columns: new[] { "Status", "InvoiceNo" });

        migrationBuilder.CreateIndex(
            name: "IX_Charges_UnitCode",
            table: "Charges",
            column: "UnitCode");

        migrationBuilder.CreateIndex(
            name: "IX_ChargeTypes_Code",
            table: "ChargeTypes",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ChargeTypes_CurrencyCode",
            table: "ChargeTypes",
            column: "CurrencyCode");

        migrationBuilder.CreateIndex(
            name: "IX_ChargeTypes_UnitCode",
            table: "ChargeTypes",
            column: "UnitCode");

        migrationBuilder.CreateIndex(
            name: "IX_ClearingEntries_EntryTypeCode",
            table: "ClearingEntries",
            column: "EntryTypeCode");

        migrationBuilder.CreateIndex(
            name: "IX_ClearingEntries_JobId",
            table: "ClearingEntries",
            column: "JobId");

        migrationBuilder.CreateIndex(
            name: "IX_ClearingEntries_NextUnitCode",
            table: "ClearingEntries",
            column: "NextUnitCode");

        migrationBuilder.CreateIndex(
            name: "IX_ComplianceDocs_DocTypeId_DriverId",
            table: "ComplianceDocs",
            columns: new[] { "DocTypeId", "DriverId" },
            unique: true,
            filter: "\"DriverId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ComplianceDocs_DocTypeId_VehicleReg",
            table: "ComplianceDocs",
            columns: new[] { "DocTypeId", "VehicleReg" },
            unique: true,
            filter: "\"VehicleReg\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ComplianceDocs_DriverId",
            table: "ComplianceDocs",
            column: "DriverId");

        migrationBuilder.CreateIndex(
            name: "IX_ComplianceDocs_VehicleReg",
            table: "ComplianceDocs",
            column: "VehicleReg");

        migrationBuilder.CreateIndex(
            name: "IX_ComplianceDocTypes_AppliesTo_Name",
            table: "ComplianceDocTypes",
            columns: new[] { "AppliesTo", "Name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ContainerEvents_ContainerId",
            table: "ContainerEvents",
            column: "ContainerId");

        migrationBuilder.CreateIndex(
            name: "IX_Containers_ClearingId",
            table: "Containers",
            column: "ClearingId");

        migrationBuilder.CreateIndex(
            name: "IX_Containers_ContainerTypeCode",
            table: "Containers",
            column: "ContainerTypeCode");

        migrationBuilder.CreateIndex(
            name: "IX_Containers_DepotId",
            table: "Containers",
            column: "DepotId");

        migrationBuilder.CreateIndex(
            name: "IX_Containers_JobId",
            table: "Containers",
            column: "JobId");

        migrationBuilder.CreateIndex(
            name: "IX_Containers_Number",
            table: "Containers",
            column: "Number",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Customers_Code",
            table: "Customers",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Customers_CountryCode",
            table: "Customers",
            column: "CountryCode");

        migrationBuilder.CreateIndex(
            name: "IX_Customers_CurrencyCode",
            table: "Customers",
            column: "CurrencyCode");

        migrationBuilder.CreateIndex(
            name: "IX_Customers_Name",
            table: "Customers",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Drivers_EmployerSupplierId",
            table: "Drivers",
            column: "EmployerSupplierId");

        migrationBuilder.CreateIndex(
            name: "IX_Drivers_Name",
            table: "Drivers",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_CurrencyCode",
            table: "Expenses",
            column: "CurrencyCode");

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_ExpenseTypeId",
            table: "Expenses",
            column: "ExpenseTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_JobId",
            table: "Expenses",
            column: "JobId");

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_Status",
            table: "Expenses",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_SupplierId",
            table: "Expenses",
            column: "SupplierId");

        migrationBuilder.CreateIndex(
            name: "IX_ExpenseTypes_UnitCode_Name",
            table: "ExpenseTypes",
            columns: new[] { "UnitCode", "Name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_FillingMasters_DriverId",
            table: "FillingMasters",
            column: "DriverId");

        migrationBuilder.CreateIndex(
            name: "IX_FillingMasters_JobId",
            table: "FillingMasters",
            column: "JobId");

        migrationBuilder.CreateIndex(
            name: "IX_FillingMasters_RouteCode",
            table: "FillingMasters",
            column: "RouteCode");

        migrationBuilder.CreateIndex(
            name: "IX_FillingMasters_TrailerReg",
            table: "FillingMasters",
            column: "TrailerReg");

        migrationBuilder.CreateIndex(
            name: "IX_FillingMasters_TruckReg",
            table: "FillingMasters",
            column: "TruckReg");

        migrationBuilder.CreateIndex(
            name: "IX_FmLines_CostItemCode",
            table: "FmLines",
            column: "CostItemCode");

        migrationBuilder.CreateIndex(
            name: "IX_FmLines_FillingMasterId_CostItemCode",
            table: "FmLines",
            columns: new[] { "FillingMasterId", "CostItemCode" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Handoffs_FromUnitCode",
            table: "Handoffs",
            column: "FromUnitCode");

        migrationBuilder.CreateIndex(
            name: "IX_Handoffs_JobId",
            table: "Handoffs",
            column: "JobId");

        migrationBuilder.CreateIndex(
            name: "IX_Handoffs_UnitCode_State",
            table: "Handoffs",
            columns: new[] { "UnitCode", "State" });

        migrationBuilder.CreateIndex(
            name: "IX_InspectionCategories_DefaultMechanicId",
            table: "InspectionCategories",
            column: "DefaultMechanicId");

        migrationBuilder.CreateIndex(
            name: "IX_InspectionCategories_Name",
            table: "InspectionCategories",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_InspectionDefects_InspectionId",
            table: "InspectionDefects",
            column: "InspectionId");

        migrationBuilder.CreateIndex(
            name: "IX_InspectionDefects_InspectionItemId",
            table: "InspectionDefects",
            column: "InspectionItemId");

        migrationBuilder.CreateIndex(
            name: "IX_InspectionItems_CategoryId_Name",
            table: "InspectionItems",
            columns: new[] { "CategoryId", "Name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_InspectionItems_DefaultPartCode",
            table: "InspectionItems",
            column: "DefaultPartCode");

        migrationBuilder.CreateIndex(
            name: "IX_Inspections_VehicleReg",
            table: "Inspections",
            column: "VehicleReg");

        migrationBuilder.CreateIndex(
            name: "IX_InvoiceLines_ChargeId",
            table: "InvoiceLines",
            column: "ChargeId");

        migrationBuilder.CreateIndex(
            name: "IX_InvoiceLines_InvoiceNo",
            table: "InvoiceLines",
            column: "InvoiceNo");

        migrationBuilder.CreateIndex(
            name: "IX_InvoiceLines_JobId",
            table: "InvoiceLines",
            column: "JobId");

        migrationBuilder.CreateIndex(
            name: "IX_InvoiceLines_UnitCode",
            table: "InvoiceLines",
            column: "UnitCode");

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_CurrencyCode",
            table: "Invoices",
            column: "CurrencyCode");

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_CustomerId",
            table: "Invoices",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_SbuCode",
            table: "Invoices",
            column: "SbuCode");

        migrationBuilder.CreateIndex(
            name: "IX_JobCards_InspectionId",
            table: "JobCards",
            column: "InspectionId");

        migrationBuilder.CreateIndex(
            name: "IX_JobCards_VehicleReg_Closed",
            table: "JobCards",
            columns: new[] { "VehicleReg", "Closed" });

        migrationBuilder.CreateIndex(
            name: "IX_JobCardTasks_CategoryId",
            table: "JobCardTasks",
            column: "CategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_JobCardTasks_JobCardId",
            table: "JobCardTasks",
            column: "JobCardId");

        migrationBuilder.CreateIndex(
            name: "IX_JobCardTasks_MechanicId",
            table: "JobCardTasks",
            column: "MechanicId");

        migrationBuilder.CreateIndex(
            name: "IX_JobCardTasks_PartCode",
            table: "JobCardTasks",
            column: "PartCode");

        migrationBuilder.CreateIndex(
            name: "IX_JobDocuments_DocumentTypeId",
            table: "JobDocuments",
            column: "DocumentTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_JobDocuments_JobId",
            table: "JobDocuments",
            column: "JobId");

        migrationBuilder.CreateIndex(
            name: "IX_JobDocumentTypes_UnitCode_Name",
            table: "JobDocumentTypes",
            columns: new[] { "UnitCode", "Name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_JobLegs_JobId_UnitCode",
            table: "JobLegs",
            columns: new[] { "JobId", "UnitCode" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_JobLegs_LocationId",
            table: "JobLegs",
            column: "LocationId");

        migrationBuilder.CreateIndex(
            name: "IX_JobLegs_Number",
            table: "JobLegs",
            column: "Number",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_JobLegs_UnitCode",
            table: "JobLegs",
            column: "UnitCode");

        migrationBuilder.CreateIndex(
            name: "IX_Jobs_CustomerId",
            table: "Jobs",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_Jobs_Stage",
            table: "Jobs",
            column: "Stage");

        migrationBuilder.CreateIndex(
            name: "IX_Locations_Code",
            table: "Locations",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Locations_CountryCode",
            table: "Locations",
            column: "CountryCode");

        migrationBuilder.CreateIndex(
            name: "IX_Mechanics_Name",
            table: "Mechanics",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Parts_SupplierId",
            table: "Parts",
            column: "SupplierId");

        migrationBuilder.CreateIndex(
            name: "IX_RouteCostLines_CostItemCode",
            table: "RouteCostLines",
            column: "CostItemCode");

        migrationBuilder.CreateIndex(
            name: "IX_RouteCostLines_RouteCode_CostItemCode",
            table: "RouteCostLines",
            columns: new[] { "RouteCode", "CostItemCode" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Routes_DestinationId",
            table: "Routes",
            column: "DestinationId");

        migrationBuilder.CreateIndex(
            name: "IX_Routes_OriginId",
            table: "Routes",
            column: "OriginId");

        migrationBuilder.CreateIndex(
            name: "IX_Routes_VehicleTypeCode",
            table: "Routes",
            column: "VehicleTypeCode");

        migrationBuilder.CreateIndex(
            name: "IX_RouteStops_LocationId",
            table: "RouteStops",
            column: "LocationId");

        migrationBuilder.CreateIndex(
            name: "IX_RouteStops_RouteCode_Seq",
            table: "RouteStops",
            columns: new[] { "RouteCode", "Seq" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ShipmentOrders_DriverId",
            table: "ShipmentOrders",
            column: "DriverId");

        migrationBuilder.CreateIndex(
            name: "IX_ShipmentOrders_FillingMasterId",
            table: "ShipmentOrders",
            column: "FillingMasterId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ShipmentOrders_JobId",
            table: "ShipmentOrders",
            column: "JobId");

        migrationBuilder.CreateIndex(
            name: "IX_ShipmentOrders_RouteCode",
            table: "ShipmentOrders",
            column: "RouteCode");

        migrationBuilder.CreateIndex(
            name: "IX_ShipmentOrders_TruckReg",
            table: "ShipmentOrders",
            column: "TruckReg");

        migrationBuilder.CreateIndex(
            name: "IX_SparePartRequests_PartCode",
            table: "SparePartRequests",
            column: "PartCode");

        migrationBuilder.CreateIndex(
            name: "IX_SparePartRequests_TaskId",
            table: "SparePartRequests",
            column: "TaskId");

        migrationBuilder.CreateIndex(
            name: "IX_Suppliers_Code",
            table: "Suppliers",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Suppliers_CurrencyCode",
            table: "Suppliers",
            column: "CurrencyCode");

        migrationBuilder.CreateIndex(
            name: "IX_Suppliers_Name",
            table: "Suppliers",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Timeline_JobId_Date",
            table: "Timeline",
            columns: new[] { "JobId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_Timeline_UnitCode",
            table: "Timeline",
            column: "UnitCode");

        migrationBuilder.CreateIndex(
            name: "IX_TrackingAlerts_ShipmentOrderId",
            table: "TrackingAlerts",
            column: "ShipmentOrderId");

        migrationBuilder.CreateIndex(
            name: "IX_Trailers_FleetNo",
            table: "Trailers",
            column: "FleetNo",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Trailers_VehicleTypeCode",
            table: "Trailers",
            column: "VehicleTypeCode");

        migrationBuilder.CreateIndex(
            name: "IX_TransportRequests_CustomerId",
            table: "TransportRequests",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_TransportRequests_JobId",
            table: "TransportRequests",
            column: "JobId");

        migrationBuilder.CreateIndex(
            name: "IX_TransportRequestUnits_UnitCode",
            table: "TransportRequestUnits",
            column: "UnitCode");

        migrationBuilder.CreateIndex(
            name: "IX_TyrePositions_TyreSizeCode",
            table: "TyrePositions",
            column: "TyreSizeCode");

        migrationBuilder.CreateIndex(
            name: "IX_Tyres_PositionCode",
            table: "Tyres",
            column: "PositionCode");

        migrationBuilder.CreateIndex(
            name: "IX_Tyres_TrailerReg_PositionCode",
            table: "Tyres",
            columns: new[] { "TrailerReg", "PositionCode" },
            unique: true,
            filter: "\"TrailerReg\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Tyres_TyreSizeCode",
            table: "Tyres",
            column: "TyreSizeCode");

        migrationBuilder.CreateIndex(
            name: "IX_Tyres_VehicleReg_PositionCode",
            table: "Tyres",
            columns: new[] { "VehicleReg", "PositionCode" },
            unique: true,
            filter: "\"VehicleReg\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Users_CustomerId",
            table: "Users",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_Users_DriverId",
            table: "Users",
            column: "DriverId");

        migrationBuilder.CreateIndex(
            name: "IX_Users_Username",
            table: "Users",
            column: "Username",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Vehicles_DefaultDriverId",
            table: "Vehicles",
            column: "DefaultDriverId");

        migrationBuilder.CreateIndex(
            name: "IX_Vehicles_DefaultTrailerReg",
            table: "Vehicles",
            column: "DefaultTrailerReg");

        migrationBuilder.CreateIndex(
            name: "IX_Vehicles_FleetNo",
            table: "Vehicles",
            column: "FleetNo",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Vehicles_OwnerSupplierId",
            table: "Vehicles",
            column: "OwnerSupplierId");

        migrationBuilder.CreateIndex(
            name: "IX_Vehicles_VehicleTypeCode",
            table: "Vehicles",
            column: "VehicleTypeCode");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Activity");

        migrationBuilder.DropTable(
            name: "ComplianceDocs");

        migrationBuilder.DropTable(
            name: "ContainerEvents");

        migrationBuilder.DropTable(
            name: "Expenses");

        migrationBuilder.DropTable(
            name: "FmLines");

        migrationBuilder.DropTable(
            name: "Handoffs");

        migrationBuilder.DropTable(
            name: "InspectionDefects");

        migrationBuilder.DropTable(
            name: "InvoiceLines");

        migrationBuilder.DropTable(
            name: "JobDocuments");

        migrationBuilder.DropTable(
            name: "JobLegs");

        migrationBuilder.DropTable(
            name: "RouteCostLines");

        migrationBuilder.DropTable(
            name: "RouteStops");

        migrationBuilder.DropTable(
            name: "Sequences");

        migrationBuilder.DropTable(
            name: "Settings");

        migrationBuilder.DropTable(
            name: "SparePartRequests");

        migrationBuilder.DropTable(
            name: "Timeline");

        migrationBuilder.DropTable(
            name: "TrackingAlerts");

        migrationBuilder.DropTable(
            name: "TransportRequestUnits");

        migrationBuilder.DropTable(
            name: "Tyres");

        migrationBuilder.DropTable(
            name: "Users");

        migrationBuilder.DropTable(
            name: "ComplianceDocTypes");

        migrationBuilder.DropTable(
            name: "Containers");

        migrationBuilder.DropTable(
            name: "ExpenseTypes");

        migrationBuilder.DropTable(
            name: "InspectionItems");

        migrationBuilder.DropTable(
            name: "Charges");

        migrationBuilder.DropTable(
            name: "JobDocumentTypes");

        migrationBuilder.DropTable(
            name: "CostItems");

        migrationBuilder.DropTable(
            name: "JobCardTasks");

        migrationBuilder.DropTable(
            name: "ShipmentOrders");

        migrationBuilder.DropTable(
            name: "TransportRequests");

        migrationBuilder.DropTable(
            name: "TyrePositions");

        migrationBuilder.DropTable(
            name: "ClearingEntries");

        migrationBuilder.DropTable(
            name: "ContainerTypes");

        migrationBuilder.DropTable(
            name: "ChargeTypes");

        migrationBuilder.DropTable(
            name: "Invoices");

        migrationBuilder.DropTable(
            name: "InspectionCategories");

        migrationBuilder.DropTable(
            name: "JobCards");

        migrationBuilder.DropTable(
            name: "Parts");

        migrationBuilder.DropTable(
            name: "FillingMasters");

        migrationBuilder.DropTable(
            name: "TyreSizes");

        migrationBuilder.DropTable(
            name: "EntryTypes");

        migrationBuilder.DropTable(
            name: "BusinessUnits");

        migrationBuilder.DropTable(
            name: "Mechanics");

        migrationBuilder.DropTable(
            name: "Inspections");

        migrationBuilder.DropTable(
            name: "Jobs");

        migrationBuilder.DropTable(
            name: "Routes");

        migrationBuilder.DropTable(
            name: "Vehicles");

        migrationBuilder.DropTable(
            name: "Customers");

        migrationBuilder.DropTable(
            name: "Locations");

        migrationBuilder.DropTable(
            name: "Drivers");

        migrationBuilder.DropTable(
            name: "Trailers");

        migrationBuilder.DropTable(
            name: "Countries");

        migrationBuilder.DropTable(
            name: "Suppliers");

        migrationBuilder.DropTable(
            name: "VehicleTypes");

        migrationBuilder.DropTable(
            name: "Currencies");
    }
}
