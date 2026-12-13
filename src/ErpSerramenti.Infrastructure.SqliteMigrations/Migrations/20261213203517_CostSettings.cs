using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpSerramenti.Infrastructure.SqliteMigrations.Migrations
{
    /// <inheritdoc />
    public partial class CostSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cost_settings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    LaborHourlyRate = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    LaborMinutesPerPiece = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    LaborMinutesPerSash = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    LaborMinutesPerSquareMeter = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    OverheadPercent = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    MarkupPercent = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cost_settings", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cost_settings");
        }
    }
}
