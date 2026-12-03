using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Escape_room.Data.Migrations
{
    /// <inheritdoc />
    public partial class RunMaxRoom : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaxRoomOrder",
                table: "Runs",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaxRoomOrder",
                table: "Runs");
        }
    }
}
