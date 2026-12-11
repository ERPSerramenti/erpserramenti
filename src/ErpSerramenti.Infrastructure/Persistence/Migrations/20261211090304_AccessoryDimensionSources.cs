using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpSerramenti.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AccessoryDimensionSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "HeightSource",
                table: "accessories",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "WindowHeight");

            migrationBuilder.AddColumn<string>(
                name: "WidthSource",
                table: "accessories",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "WindowWidth");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HeightSource",
                table: "accessories");

            migrationBuilder.DropColumn(
                name: "WidthSource",
                table: "accessories");
        }
    }
}
