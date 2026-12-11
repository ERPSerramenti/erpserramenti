using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpSerramenti.Infrastructure.SqliteMigrations.Migrations
{
    /// <inheritdoc />
    public partial class InitialSqlite : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "company_profiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    VatNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    TaxCode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    Address = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    PostalCode = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    City = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Province = table.Column<string>(type: "TEXT", maxLength: 5, nullable: true),
                    Country = table.Column<string>(type: "TEXT", maxLength: 2, nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Phone = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Logo = table.Column<byte[]>(type: "BLOB", nullable: true),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_company_profiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "finishes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Type = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Side = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ColorReference = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    CostUnit = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    CostAmount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    SalesSurchargePercent = table.Column<decimal>(type: "TEXT", precision: 9, scale: 4, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_finishes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "openings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Category = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Movement = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    HasHandle = table.Column<bool>(type: "INTEGER", nullable: false),
                    HandleSide = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    HingeSide = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_openings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "option_groups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    IsRequired = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_option_groups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "payment_terms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_terms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "price_lists",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_price_lists", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Username = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    DisplayName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    PasswordHash = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Role = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastLoginAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "option_values",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OptionGroupId = table.Column<int>(type: "INTEGER", nullable: false),
                    Code = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_option_values", x => x.Id);
                    table.ForeignKey(
                        name: "FK_option_values_option_groups_OptionGroupId",
                        column: x => x.OptionGroupId,
                        principalTable: "option_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "parties",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    IsCustomer = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsSupplier = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsSystemManufacturer = table.Column<bool>(type: "INTEGER", nullable: false),
                    VatNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    TaxCode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Pec = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Phone = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    SdiCode = table.Column<string>(type: "TEXT", maxLength: 7, nullable: true),
                    PaymentTermId = table.Column<int>(type: "INTEGER", nullable: true),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_parties_payment_terms_PaymentTermId",
                        column: x => x.PaymentTermId,
                        principalTable: "payment_terms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "surcharges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PriceListId = table.Column<int>(type: "INTEGER", nullable: false),
                    Kind = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    Mode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_surcharges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_surcharges_price_lists_PriceListId",
                        column: x => x.PriceListId,
                        principalTable: "price_lists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "articles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Category = table.Column<int>(type: "INTEGER", maxLength: 20, nullable: false),
                    Unit = table.Column<int>(type: "INTEGER", maxLength: 20, nullable: false),
                    SupplierId = table.Column<int>(type: "INTEGER", nullable: true),
                    SupplierCode = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_articles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_articles_parties_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "glasses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ManufacturerId = table.Column<int>(type: "INTEGER", nullable: true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ThicknessMm = table.Column<decimal>(type: "TEXT", precision: 9, scale: 2, nullable: false),
                    Ug = table.Column<decimal>(type: "TEXT", precision: 9, scale: 3, nullable: true),
                    G = table.Column<decimal>(type: "TEXT", precision: 9, scale: 3, nullable: true),
                    Rw = table.Column<int>(type: "INTEGER", nullable: true),
                    IsInsulatedUnit = table.Column<bool>(type: "INTEGER", nullable: false),
                    Composition = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_glasses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_glasses_parties_ManufacturerId",
                        column: x => x.ManufacturerId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "party_addresses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PartyId = table.Column<int>(type: "INTEGER", nullable: false),
                    Kind = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Street = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    PostalCode = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    City = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Province = table.Column<string>(type: "TEXT", maxLength: 5, nullable: true),
                    Country = table.Column<string>(type: "TEXT", maxLength: 2, nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_party_addresses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_party_addresses_parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "party_contacts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PartyId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Role = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Email = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Phone = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_party_contacts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_party_contacts_parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "profile_systems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ManufacturerId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Material = table.Column<int>(type: "INTEGER", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_profile_systems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_profile_systems_parties_ManufacturerId",
                        column: x => x.ManufacturerId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sales_documents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Kind = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Year = table.Column<int>(type: "INTEGER", nullable: false),
                    Number = table.Column<int>(type: "INTEGER", nullable: false),
                    Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    CustomerId = table.Column<int>(type: "INTEGER", nullable: false),
                    PriceListId = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Reference = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    DiscountPercent = table.Column<decimal>(type: "TEXT", precision: 5, scale: 2, nullable: false),
                    VatRate = table.Column<decimal>(type: "TEXT", precision: 5, scale: 2, nullable: false),
                    SourceDocumentId = table.Column<int>(type: "INTEGER", nullable: true),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_documents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sales_documents_parties_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sales_documents_price_lists_PriceListId",
                        column: x => x.PriceListId,
                        principalTable: "price_lists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sales_documents_sales_documents_SourceDocumentId",
                        column: x => x.SourceDocumentId,
                        principalTable: "sales_documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "accessories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Category = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    QuantityMode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    FixedQuantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    ArticleId = table.Column<int>(type: "INTEGER", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    WidthSource = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    HeightSource = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    WidthCorrectionMm = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    HeightCorrectionMm = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    DepthMm = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: true),
                    CostAmount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    CostUnit = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_accessories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_accessories_articles_ArticleId",
                        column: x => x.ArticleId,
                        principalTable: "articles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "opening_types",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Category = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    MinWidthMm = table.Column<int>(type: "INTEGER", nullable: false),
                    MaxWidthMm = table.Column<int>(type: "INTEGER", nullable: false),
                    MinHeightMm = table.Column<int>(type: "INTEGER", nullable: false),
                    MaxHeightMm = table.Column<int>(type: "INTEGER", nullable: false),
                    DefaultGlassId = table.Column<int>(type: "INTEGER", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    LayoutJson = table.Column<string>(type: "TEXT", nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_types", x => x.Id);
                    table.ForeignKey(
                        name: "FK_opening_types_glasses_DefaultGlassId",
                        column: x => x.DefaultGlassId,
                        principalTable: "glasses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hardware_sheets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    SystemId = table.Column<int>(type: "INTEGER", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    ConnectionKind = table.Column<int>(type: "INTEGER", nullable: false),
                    ProviderName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Address = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    ExternalCode = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    AccessKey = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    LastImportFileName = table.Column<string>(type: "TEXT", maxLength: 260, nullable: true),
                    LastImportedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hardware_sheets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_hardware_sheets_profile_systems_SystemId",
                        column: x => x.SystemId,
                        principalTable: "profile_systems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "profiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SystemId = table.Column<int>(type: "INTEGER", nullable: false),
                    Code = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Role = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    face_width = table.Column<decimal>(type: "TEXT", precision: 9, scale: 2, nullable: false),
                    depth = table.Column<decimal>(type: "TEXT", precision: 9, scale: 2, nullable: false),
                    overlap = table.Column<decimal>(type: "TEXT", precision: 9, scale: 2, nullable: false),
                    rebate = table.Column<decimal>(type: "TEXT", precision: 9, scale: 2, nullable: false),
                    glazing_depth = table.Column<decimal>(type: "TEXT", precision: 9, scale: 2, nullable: false),
                    clearance = table.Column<decimal>(type: "TEXT", precision: 9, scale: 2, nullable: false),
                    WeightKgPerMeter = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    BarLengthMm = table.Column<int>(type: "INTEGER", nullable: false),
                    WeldAllowanceMm = table.Column<decimal>(type: "TEXT", precision: 9, scale: 2, nullable: false),
                    CornerJoint = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    SectionFileName = table.Column<string>(type: "TEXT", maxLength: 260, nullable: true),
                    SectionFile = table.Column<byte[]>(type: "BLOB", nullable: true),
                    SectionOutline = table.Column<string>(type: "TEXT", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    HardwareChannelMm = table.Column<decimal>(type: "TEXT", nullable: true),
                    FrameInnerRebateMm = table.Column<decimal>(type: "TEXT", nullable: true),
                    MeetingOverlapMm = table.Column<decimal>(type: "TEXT", nullable: true),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_profiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_profiles_profile_systems_SystemId",
                        column: x => x.SystemId,
                        principalTable: "profile_systems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sales_document_lines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DocumentId = table.Column<int>(type: "INTEGER", nullable: false),
                    Sequence = table.Column<int>(type: "INTEGER", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    UnitCost = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    DiscountPercent = table.Column<decimal>(type: "TEXT", precision: 5, scale: 2, nullable: false),
                    configuration_json = table.Column<string>(type: "TEXT", nullable: true),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_document_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sales_document_lines_sales_documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "sales_documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "price_tables",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PriceListId = table.Column<int>(type: "INTEGER", nullable: false),
                    OpeningTypeId = table.Column<int>(type: "INTEGER", nullable: false),
                    SystemId = table.Column<int>(type: "INTEGER", nullable: true),
                    Mode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    PricePerSquareMeter = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    MinimumSquareMeters = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_price_tables", x => x.Id);
                    table.ForeignKey(
                        name: "FK_price_tables_opening_types_OpeningTypeId",
                        column: x => x.OpeningTypeId,
                        principalTable: "opening_types",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_price_tables_price_lists_PriceListId",
                        column: x => x.PriceListId,
                        principalTable: "price_lists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_price_tables_profile_systems_SystemId",
                        column: x => x.SystemId,
                        principalTable: "profile_systems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hardware_sheet_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    HardwareSheetId = table.Column<int>(type: "INTEGER", nullable: false),
                    OpeningId = table.Column<int>(type: "INTEGER", nullable: false),
                    SashIndex = table.Column<int>(type: "INTEGER", nullable: true),
                    ArticleCode = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Side = table.Column<int>(type: "INTEGER", nullable: false),
                    Reference = table.Column<int>(type: "INTEGER", nullable: false),
                    PositionMm = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    Length1Mm = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: true),
                    Length2Mm = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: true),
                    Seat = table.Column<int>(type: "INTEGER", nullable: false),
                    Machining = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Sequence = table.Column<int>(type: "INTEGER", nullable: false),
                    HandleHeightMm = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: true),
                    TrimSide1Mm = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: true),
                    TrimSide2Mm = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: true),
                    Cost = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    LockingPinPositionsMm = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hardware_sheet_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_hardware_sheet_items_hardware_sheets_HardwareSheetId",
                        column: x => x.HardwareSheetId,
                        principalTable: "hardware_sheets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_hardware_sheet_items_openings_OpeningId",
                        column: x => x.OpeningId,
                        principalTable: "openings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "cost_rules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProfileId = table.Column<int>(type: "INTEGER", nullable: true),
                    ArticleId = table.Column<int>(type: "INTEGER", nullable: true),
                    GlassId = table.Column<int>(type: "INTEGER", nullable: true),
                    SupplierId = table.Column<int>(type: "INTEGER", nullable: true),
                    Unit = table.Column<int>(type: "INTEGER", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    MinimumQuantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cost_rules", x => x.Id);
                    table.CheckConstraint("ck_cost_rules_single_item", "(CASE WHEN \"ProfileId\" IS NULL THEN 0 ELSE 1 END) + (CASE WHEN \"ArticleId\" IS NULL THEN 0 ELSE 1 END) + (CASE WHEN \"GlassId\" IS NULL THEN 0 ELSE 1 END) = 1");
                    table.ForeignKey(
                        name: "FK_cost_rules_articles_ArticleId",
                        column: x => x.ArticleId,
                        principalTable: "articles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cost_rules_glasses_GlassId",
                        column: x => x.GlassId,
                        principalTable: "glasses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cost_rules_parties_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cost_rules_profiles_ProfileId",
                        column: x => x.ProfileId,
                        principalTable: "profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "price_cells",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PriceTableId = table.Column<int>(type: "INTEGER", nullable: false),
                    WidthMm = table.Column<int>(type: "INTEGER", nullable: false),
                    HeightMm = table.Column<int>(type: "INTEGER", nullable: false),
                    Price = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_price_cells", x => x.Id);
                    table.ForeignKey(
                        name: "FK_price_cells_price_tables_PriceTableId",
                        column: x => x.PriceTableId,
                        principalTable: "price_tables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "hardware_screw_holes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    XMm = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    ScrewType = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    HardwareSheetItemId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hardware_screw_holes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_hardware_screw_holes_hardware_sheet_items_HardwareSheetItemId",
                        column: x => x.HardwareSheetItemId,
                        principalTable: "hardware_sheet_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_accessories_ArticleId",
                table: "accessories",
                column: "ArticleId");

            migrationBuilder.CreateIndex(
                name: "IX_accessories_Code",
                table: "accessories",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_articles_Code",
                table: "articles",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_articles_SupplierId",
                table: "articles",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_cost_rules_ArticleId",
                table: "cost_rules",
                column: "ArticleId");

            migrationBuilder.CreateIndex(
                name: "IX_cost_rules_GlassId",
                table: "cost_rules",
                column: "GlassId");

            migrationBuilder.CreateIndex(
                name: "IX_cost_rules_ProfileId",
                table: "cost_rules",
                column: "ProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_cost_rules_SupplierId",
                table: "cost_rules",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_finishes_Code",
                table: "finishes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_glasses_Code",
                table: "glasses",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_glasses_ManufacturerId",
                table: "glasses",
                column: "ManufacturerId");

            migrationBuilder.CreateIndex(
                name: "IX_hardware_screw_holes_HardwareSheetItemId",
                table: "hardware_screw_holes",
                column: "HardwareSheetItemId");

            migrationBuilder.CreateIndex(
                name: "IX_hardware_sheet_items_HardwareSheetId_OpeningId",
                table: "hardware_sheet_items",
                columns: new[] { "HardwareSheetId", "OpeningId" });

            migrationBuilder.CreateIndex(
                name: "IX_hardware_sheet_items_OpeningId",
                table: "hardware_sheet_items",
                column: "OpeningId");

            migrationBuilder.CreateIndex(
                name: "IX_hardware_sheets_Code",
                table: "hardware_sheets",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_hardware_sheets_SystemId",
                table: "hardware_sheets",
                column: "SystemId");

            migrationBuilder.CreateIndex(
                name: "IX_opening_types_Code",
                table: "opening_types",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_opening_types_DefaultGlassId",
                table: "opening_types",
                column: "DefaultGlassId");

            migrationBuilder.CreateIndex(
                name: "IX_openings_Code",
                table: "openings",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_option_groups_Code",
                table: "option_groups",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_option_values_OptionGroupId_Code",
                table: "option_values",
                columns: new[] { "OptionGroupId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_parties_Code",
                table: "parties",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_parties_Name",
                table: "parties",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_parties_PaymentTermId",
                table: "parties",
                column: "PaymentTermId");

            migrationBuilder.CreateIndex(
                name: "IX_party_addresses_PartyId",
                table: "party_addresses",
                column: "PartyId");

            migrationBuilder.CreateIndex(
                name: "IX_party_contacts_PartyId",
                table: "party_contacts",
                column: "PartyId");

            migrationBuilder.CreateIndex(
                name: "IX_payment_terms_Code",
                table: "payment_terms",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_price_cells_PriceTableId_WidthMm_HeightMm",
                table: "price_cells",
                columns: new[] { "PriceTableId", "WidthMm", "HeightMm" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_price_lists_Code",
                table: "price_lists",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_price_tables_OpeningTypeId",
                table: "price_tables",
                column: "OpeningTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_price_tables_PriceListId_OpeningTypeId_SystemId",
                table: "price_tables",
                columns: new[] { "PriceListId", "OpeningTypeId", "SystemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_price_tables_SystemId",
                table: "price_tables",
                column: "SystemId");

            migrationBuilder.CreateIndex(
                name: "IX_profile_systems_ManufacturerId_Name",
                table: "profile_systems",
                columns: new[] { "ManufacturerId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_profiles_SystemId_Code",
                table: "profiles",
                columns: new[] { "SystemId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sales_document_lines_DocumentId",
                table: "sales_document_lines",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_sales_documents_CustomerId",
                table: "sales_documents",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_sales_documents_Kind_Year_Number",
                table: "sales_documents",
                columns: new[] { "Kind", "Year", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sales_documents_PriceListId",
                table: "sales_documents",
                column: "PriceListId");

            migrationBuilder.CreateIndex(
                name: "IX_sales_documents_SourceDocumentId",
                table: "sales_documents",
                column: "SourceDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_surcharges_PriceListId_Kind_ItemId",
                table: "surcharges",
                columns: new[] { "PriceListId", "Kind", "ItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_Username",
                table: "users",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "accessories");

            migrationBuilder.DropTable(
                name: "company_profiles");

            migrationBuilder.DropTable(
                name: "cost_rules");

            migrationBuilder.DropTable(
                name: "finishes");

            migrationBuilder.DropTable(
                name: "hardware_screw_holes");

            migrationBuilder.DropTable(
                name: "option_values");

            migrationBuilder.DropTable(
                name: "party_addresses");

            migrationBuilder.DropTable(
                name: "party_contacts");

            migrationBuilder.DropTable(
                name: "price_cells");

            migrationBuilder.DropTable(
                name: "sales_document_lines");

            migrationBuilder.DropTable(
                name: "surcharges");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "articles");

            migrationBuilder.DropTable(
                name: "profiles");

            migrationBuilder.DropTable(
                name: "hardware_sheet_items");

            migrationBuilder.DropTable(
                name: "option_groups");

            migrationBuilder.DropTable(
                name: "price_tables");

            migrationBuilder.DropTable(
                name: "sales_documents");

            migrationBuilder.DropTable(
                name: "hardware_sheets");

            migrationBuilder.DropTable(
                name: "openings");

            migrationBuilder.DropTable(
                name: "opening_types");

            migrationBuilder.DropTable(
                name: "price_lists");

            migrationBuilder.DropTable(
                name: "profile_systems");

            migrationBuilder.DropTable(
                name: "glasses");

            migrationBuilder.DropTable(
                name: "parties");

            migrationBuilder.DropTable(
                name: "payment_terms");
        }
    }
}
