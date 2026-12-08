using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ErpSerramenti.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddArticlesGlassesCosts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "articles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Category = table.Column<int>(type: "integer", maxLength: 20, nullable: false),
                    Unit = table.Column<int>(type: "integer", maxLength: 20, nullable: false),
                    SupplierId = table.Column<int>(type: "integer", nullable: true),
                    SupplierCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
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
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ManufacturerId = table.Column<int>(type: "integer", nullable: true),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ThicknessMm = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    Ug = table.Column<decimal>(type: "numeric(9,3)", precision: 9, scale: 3, nullable: true),
                    G = table.Column<decimal>(type: "numeric(9,3)", precision: 9, scale: 3, nullable: true),
                    Rw = table.Column<int>(type: "integer", nullable: true),
                    IsInsulatedUnit = table.Column<bool>(type: "boolean", nullable: false),
                    Composition = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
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
                name: "cost_rules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProfileId = table.Column<int>(type: "integer", nullable: true),
                    ArticleId = table.Column<int>(type: "integer", nullable: true),
                    GlassId = table.Column<int>(type: "integer", nullable: true),
                    SupplierId = table.Column<int>(type: "integer", nullable: true),
                    Unit = table.Column<int>(type: "integer", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    MinimumQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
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
                        name: "FK_cost_rules_profile_systems_ProfileId",
                        column: x => x.ProfileId,
                        principalTable: "profile_systems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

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
                name: "IX_glasses_Code",
                table: "glasses",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_glasses_ManufacturerId",
                table: "glasses",
                column: "ManufacturerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cost_rules");

            migrationBuilder.DropTable(
                name: "articles");

            migrationBuilder.DropTable(
                name: "glasses");
        }
    }
}
