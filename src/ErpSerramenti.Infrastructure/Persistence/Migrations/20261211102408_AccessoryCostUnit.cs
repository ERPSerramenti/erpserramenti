using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpSerramenti.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AccessoryCostUnit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CostUnit",
                table: "accessories",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "PerPiece");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CostUnit",
                table: "accessories");
        }
    }
}
