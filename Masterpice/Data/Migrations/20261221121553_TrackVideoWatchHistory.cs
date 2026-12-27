using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masterpice.Data.Migrations
{
    /// <inheritdoc />
    public partial class TrackVideoWatchHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WatchHistory",
                table: "LessonProgress",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WatchHistory",
                table: "LessonProgress");
        }
    }
}
