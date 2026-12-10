using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpSerramenti.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProfileMeetingOverlap : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "MeetingOverlapMm",
                table: "profiles",
                type: "numeric",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MeetingOverlapMm",
                table: "profiles");
        }
    }
}
