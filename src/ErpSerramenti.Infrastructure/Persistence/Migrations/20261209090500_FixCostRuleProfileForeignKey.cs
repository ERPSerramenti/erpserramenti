using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpSerramenti.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixCostRuleProfileForeignKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_cost_rules_profile_systems_ProfileId",
                table: "cost_rules");

            migrationBuilder.AddForeignKey(
                name: "FK_cost_rules_profiles_ProfileId",
                table: "cost_rules",
                column: "ProfileId",
                principalTable: "profiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_cost_rules_profiles_ProfileId",
                table: "cost_rules");

            migrationBuilder.AddForeignKey(
                name: "FK_cost_rules_profile_systems_ProfileId",
                table: "cost_rules",
                column: "ProfileId",
                principalTable: "profile_systems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
