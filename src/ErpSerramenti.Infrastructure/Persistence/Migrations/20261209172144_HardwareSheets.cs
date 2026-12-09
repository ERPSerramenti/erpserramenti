using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ErpSerramenti.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HardwareSheets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "hardware_rules");

            migrationBuilder.DropTable(
                name: "kit_items");

            migrationBuilder.DropTable(
                name: "kits");

            migrationBuilder.AddColumn<decimal>(
                name: "FrameInnerRebateMm",
                table: "profiles",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "HardwareChannelMm",
                table: "profiles",
                type: "numeric",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "hardware_sheets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SystemId = table.Column<int>(type: "integer", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ConnectionKind = table.Column<int>(type: "integer", nullable: false),
                    ProviderName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Address = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    ExternalCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    LastImportFileName = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: true),
                    LastImportedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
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

            // Le schede già create restano: si copiano codice, nome, sistema e stato.
            // Le regole e i kit invece vengono tolti.
            migrationBuilder.Sql(
                "INSERT INTO hardware_sheets (\"Id\", \"Code\", \"Name\", \"SystemId\", \"IsActive\", \"ConnectionKind\", \"Version\") " +
                "SELECT \"Id\", \"Code\", \"Name\", \"SystemId\", \"IsActive\", 0, \"Version\" FROM hardware_rule_sets;");
            migrationBuilder.Sql(
                "SELECT setval(pg_get_serial_sequence('hardware_sheets', 'Id'), COALESCE((SELECT MAX(\"Id\") FROM hardware_sheets), 0) + 1, false);");

            migrationBuilder.DropTable(
                name: "hardware_rule_sets");

            migrationBuilder.CreateTable(
                name: "hardware_sheet_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    HardwareSheetId = table.Column<int>(type: "integer", nullable: false),
                    OpeningTypeId = table.Column<int>(type: "integer", nullable: false),
                    SashIndex = table.Column<int>(type: "integer", nullable: true),
                    ArticleCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Side = table.Column<int>(type: "integer", nullable: false),
                    Reference = table.Column<int>(type: "integer", nullable: false),
                    PositionMm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    Length1Mm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Length2Mm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Seat = table.Column<int>(type: "integer", nullable: false),
                    Machining = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    HandleHeightMm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    TrimSide1Mm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    TrimSide2Mm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Cost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LockingPinPositionsMm = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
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
                        name: "FK_hardware_sheet_items_opening_types_OpeningTypeId",
                        column: x => x.OpeningTypeId,
                        principalTable: "opening_types",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hardware_screw_holes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    XMm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    ScrewType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    HardwareSheetItemId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hardware_screw_holes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_hardware_screw_holes_hardware_sheet_items_HardwareSheetItem~",
                        column: x => x.HardwareSheetItemId,
                        principalTable: "hardware_sheet_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_hardware_screw_holes_HardwareSheetItemId",
                table: "hardware_screw_holes",
                column: "HardwareSheetItemId");

            migrationBuilder.CreateIndex(
                name: "IX_hardware_sheet_items_HardwareSheetId_OpeningTypeId",
                table: "hardware_sheet_items",
                columns: new[] { "HardwareSheetId", "OpeningTypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_hardware_sheet_items_OpeningTypeId",
                table: "hardware_sheet_items",
                column: "OpeningTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_hardware_sheets_Code",
                table: "hardware_sheets",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_hardware_sheets_SystemId",
                table: "hardware_sheets",
                column: "SystemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "hardware_screw_holes");

            migrationBuilder.DropTable(
                name: "hardware_sheet_items");

            migrationBuilder.DropTable(
                name: "hardware_sheets");

            migrationBuilder.DropColumn(
                name: "FrameInnerRebateMm",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "HardwareChannelMm",
                table: "profiles");

            migrationBuilder.CreateTable(
                name: "hardware_rule_sets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    OpeningTypeId = table.Column<int>(type: "integer", nullable: false),
                    SystemId = table.Column<int>(type: "integer", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hardware_rule_sets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_hardware_rule_sets_opening_types_OpeningTypeId",
                        column: x => x.OpeningTypeId,
                        principalTable: "opening_types",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_hardware_rule_sets_profile_systems_SystemId",
                        column: x => x.SystemId,
                        principalTable: "profile_systems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "kits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "hardware_rules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ArticleId = table.Column<int>(type: "integer", nullable: true),
                    KitId = table.Column<int>(type: "integer", nullable: true),
                    OptionValueId = table.Column<int>(type: "integer", nullable: true),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    RuleSetId = table.Column<int>(type: "integer", nullable: false),
                    SashIndex = table.Column<int>(type: "integer", nullable: true),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Side = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    max_height_mm = table.Column<int>(type: "integer", nullable: true),
                    max_width_mm = table.Column<int>(type: "integer", nullable: true),
                    min_height_mm = table.Column<int>(type: "integer", nullable: true),
                    min_width_mm = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hardware_rules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_hardware_rules_articles_ArticleId",
                        column: x => x.ArticleId,
                        principalTable: "articles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_hardware_rules_hardware_rule_sets_RuleSetId",
                        column: x => x.RuleSetId,
                        principalTable: "hardware_rule_sets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_hardware_rules_kits_KitId",
                        column: x => x.KitId,
                        principalTable: "kits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_hardware_rules_option_values_OptionValueId",
                        column: x => x.OptionValueId,
                        principalTable: "option_values",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "kit_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ArticleId = table.Column<int>(type: "integer", nullable: false),
                    KitId = table.Column<int>(type: "integer", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    max_height_mm = table.Column<int>(type: "integer", nullable: true),
                    max_width_mm = table.Column<int>(type: "integer", nullable: true),
                    min_height_mm = table.Column<int>(type: "integer", nullable: true),
                    min_width_mm = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kit_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_kit_items_articles_ArticleId",
                        column: x => x.ArticleId,
                        principalTable: "articles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kit_items_kits_KitId",
                        column: x => x.KitId,
                        principalTable: "kits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_hardware_rule_sets_Code",
                table: "hardware_rule_sets",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_hardware_rule_sets_OpeningTypeId",
                table: "hardware_rule_sets",
                column: "OpeningTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_hardware_rule_sets_SystemId",
                table: "hardware_rule_sets",
                column: "SystemId");

            migrationBuilder.CreateIndex(
                name: "IX_hardware_rules_ArticleId",
                table: "hardware_rules",
                column: "ArticleId");

            migrationBuilder.CreateIndex(
                name: "IX_hardware_rules_KitId",
                table: "hardware_rules",
                column: "KitId");

            migrationBuilder.CreateIndex(
                name: "IX_hardware_rules_OptionValueId",
                table: "hardware_rules",
                column: "OptionValueId");

            migrationBuilder.CreateIndex(
                name: "IX_hardware_rules_RuleSetId",
                table: "hardware_rules",
                column: "RuleSetId");

            migrationBuilder.CreateIndex(
                name: "IX_kit_items_ArticleId",
                table: "kit_items",
                column: "ArticleId");

            migrationBuilder.CreateIndex(
                name: "IX_kit_items_KitId",
                table: "kit_items",
                column: "KitId");

            migrationBuilder.CreateIndex(
                name: "IX_kits_Code",
                table: "kits",
                column: "Code",
                unique: true);
        }
    }
}
