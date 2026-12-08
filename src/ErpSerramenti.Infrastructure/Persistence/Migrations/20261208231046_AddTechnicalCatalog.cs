using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ErpSerramenti.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTechnicalCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "accessories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Category = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    QuantityMode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FixedQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ArticleId = table.Column<int>(type: "integer", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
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
                name: "kits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "opening_types",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SashCount = table.Column<int>(type: "integer", nullable: false),
                    MinWidthMm = table.Column<int>(type: "integer", nullable: false),
                    MaxWidthMm = table.Column<int>(type: "integer", nullable: false),
                    MinHeightMm = table.Column<int>(type: "integer", nullable: false),
                    MaxHeightMm = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_types", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "option_groups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsRequired = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_option_groups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "kit_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    KitId = table.Column<int>(type: "integer", nullable: false),
                    ArticleId = table.Column<int>(type: "integer", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    min_width_mm = table.Column<int>(type: "integer", nullable: true),
                    max_width_mm = table.Column<int>(type: "integer", nullable: true),
                    min_height_mm = table.Column<int>(type: "integer", nullable: true),
                    max_height_mm = table.Column<int>(type: "integer", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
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

            migrationBuilder.CreateTable(
                name: "hardware_rule_sets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    OpeningTypeId = table.Column<int>(type: "integer", nullable: false),
                    SystemId = table.Column<int>(type: "integer", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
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
                name: "opening_layouts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OpeningTypeId = table.Column<int>(type: "integer", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    MainSashSide = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    WithHandle = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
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

            migrationBuilder.CreateTable(
                name: "option_values",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OptionGroupId = table.Column<int>(type: "integer", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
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
                name: "hardware_rules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RuleSetId = table.Column<int>(type: "integer", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    ArticleId = table.Column<int>(type: "integer", nullable: true),
                    KitId = table.Column<int>(type: "integer", nullable: true),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    SashIndex = table.Column<int>(type: "integer", nullable: true),
                    Side = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    min_width_mm = table.Column<int>(type: "integer", nullable: true),
                    max_width_mm = table.Column<int>(type: "integer", nullable: true),
                    min_height_mm = table.Column<int>(type: "integer", nullable: true),
                    max_height_mm = table.Column<int>(type: "integer", nullable: true),
                    OptionValueId = table.Column<int>(type: "integer", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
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

            migrationBuilder.CreateIndex(
                name: "IX_opening_layouts_OpeningTypeId_Code",
                table: "opening_layouts",
                columns: new[] { "OpeningTypeId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_opening_types_Code",
                table: "opening_types",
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "accessories");

            migrationBuilder.DropTable(
                name: "hardware_rules");

            migrationBuilder.DropTable(
                name: "kit_items");

            migrationBuilder.DropTable(
                name: "opening_layouts");

            migrationBuilder.DropTable(
                name: "hardware_rule_sets");

            migrationBuilder.DropTable(
                name: "option_values");

            migrationBuilder.DropTable(
                name: "kits");

            migrationBuilder.DropTable(
                name: "opening_types");

            migrationBuilder.DropTable(
                name: "option_groups");
        }
    }
}
