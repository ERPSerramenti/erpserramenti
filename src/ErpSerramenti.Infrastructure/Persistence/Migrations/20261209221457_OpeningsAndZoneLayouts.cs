using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ErpSerramenti.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OpeningsAndZoneLayouts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_hardware_sheet_items_opening_types_OpeningTypeId",
                table: "hardware_sheet_items");

            migrationBuilder.RenameColumn(
                name: "Kind",
                table: "opening_types",
                newName: "Category");

            migrationBuilder.RenameColumn(
                name: "OpeningTypeId",
                table: "hardware_sheet_items",
                newName: "OpeningId");

            migrationBuilder.RenameIndex(
                name: "IX_hardware_sheet_items_OpeningTypeId",
                table: "hardware_sheet_items",
                newName: "IX_hardware_sheet_items_OpeningId");

            migrationBuilder.RenameIndex(
                name: "IX_hardware_sheet_items_HardwareSheetId_OpeningTypeId",
                table: "hardware_sheet_items",
                newName: "IX_hardware_sheet_items_HardwareSheetId_OpeningId");

            migrationBuilder.AddColumn<int>(
                name: "DefaultGlassId",
                table: "opening_types",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LayoutJson",
                table: "opening_types",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "openings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Category = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Movement = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    HasHandle = table.Column<bool>(type: "boolean", nullable: false),
                    HandleSide = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    HingeSide = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_openings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_opening_types_DefaultGlassId",
                table: "opening_types",
                column: "DefaultGlassId");

            migrationBuilder.CreateIndex(
                name: "IX_openings_Code",
                table: "openings",
                column: "Code",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_hardware_sheet_items_openings_OpeningId",
                table: "hardware_sheet_items",
                column: "OpeningId",
                principalTable: "openings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_opening_types_glasses_DefaultGlassId",
                table: "opening_types",
                column: "DefaultGlassId",
                principalTable: "glasses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Dati: le aperture di partenza e la conversione delle tipologie esistenti.
            // Le tipologie diventano destre: l'anta con la maniglia è a destra (cerniere a destra),
            // nelle tipologie a più ante le altre sono battenti secondarie senza maniglia.
            migrationBuilder.Sql("""
                UPDATE opening_types SET "Category" = 'Window';
                INSERT INTO openings ("Code", "Name", "Category", "Movement", "HasHandle", "HandleSide", "HingeSide", "IsActive", "Version")
                SELECT 'DK-DX', 'DK destra', 'Window', 'TiltTurn', TRUE, 'Left', 'Right', TRUE, 0
                WHERE EXISTS (SELECT 1 FROM opening_types);
                INSERT INTO openings ("Code", "Name", "Category", "Movement", "HasHandle", "HandleSide", "HingeSide", "IsActive", "Version")
                SELECT 'BAT-SX', 'Battente secondaria', 'Window', 'Casement', FALSE, NULL, 'Left', TRUE, 0
                WHERE EXISTS (SELECT 1 FROM opening_types WHERE "SashCount" > 1);
                UPDATE opening_types t SET "LayoutJson" =
                    '{"Kind":0,"Weight":1,"Children":[],"OpeningIds":['
                    || CASE WHEN t."SashCount" <= 0 THEN ''
                            ELSE concat_ws(',',
                                 NULLIF(array_to_string(array_fill((SELECT "Id" FROM openings WHERE "Code" = 'BAT-SX'), ARRAY[GREATEST(t."SashCount" - 1, 0)]), ','), ''),
                                 (SELECT "Id" FROM openings WHERE "Code" = 'DK-DX')::text)
                       END
                    || '],"OverlappingIndex":null}';
                UPDATE sales_document_lines
                   SET configuration_json = jsonb_set((configuration_json::jsonb) - 'LayoutId', '{Mirrored}',
                       to_jsonb(COALESCE((SELECT l."MainSashSide" = 'Left' FROM opening_layouts l
                                          WHERE l."Id" = (configuration_json::jsonb ->> 'LayoutId')::int), FALSE)))::text
                 WHERE configuration_json IS NOT NULL AND configuration_json <> '';
                """);

            migrationBuilder.DropTable(
                name: "opening_layouts");

            migrationBuilder.DropColumn(
                name: "SashCount",
                table: "opening_types");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_hardware_sheet_items_openings_OpeningId",
                table: "hardware_sheet_items");

            migrationBuilder.DropForeignKey(
                name: "FK_opening_types_glasses_DefaultGlassId",
                table: "opening_types");

            migrationBuilder.DropTable(
                name: "openings");

            migrationBuilder.DropIndex(
                name: "IX_opening_types_DefaultGlassId",
                table: "opening_types");

            migrationBuilder.DropColumn(
                name: "DefaultGlassId",
                table: "opening_types");

            migrationBuilder.DropColumn(
                name: "LayoutJson",
                table: "opening_types");

            migrationBuilder.RenameColumn(
                name: "Category",
                table: "opening_types",
                newName: "Kind");

            migrationBuilder.RenameColumn(
                name: "OpeningId",
                table: "hardware_sheet_items",
                newName: "OpeningTypeId");

            migrationBuilder.RenameIndex(
                name: "IX_hardware_sheet_items_OpeningId",
                table: "hardware_sheet_items",
                newName: "IX_hardware_sheet_items_OpeningTypeId");

            migrationBuilder.RenameIndex(
                name: "IX_hardware_sheet_items_HardwareSheetId_OpeningId",
                table: "hardware_sheet_items",
                newName: "IX_hardware_sheet_items_HardwareSheetId_OpeningTypeId");

            migrationBuilder.AddColumn<int>(
                name: "SashCount",
                table: "opening_types",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "opening_layouts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MainSashSide = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    OpeningTypeId = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    WithHandle = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_layouts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_opening_layouts_opening_types_OpeningTypeId",
                        column: x => x.OpeningTypeId,
                        principalTable: "opening_types",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_opening_layouts_OpeningTypeId_Code",
                table: "opening_layouts",
                columns: new[] { "OpeningTypeId", "Code" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_hardware_sheet_items_opening_types_OpeningTypeId",
                table: "hardware_sheet_items",
                column: "OpeningTypeId",
                principalTable: "opening_types",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
