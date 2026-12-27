using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Masterpice.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261212130100_AddProjectInterviews")]
public sealed class AddProjectInterviews : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>("InterviewAt", "ProjectApplications", "datetimeoffset", nullable: true);
        migrationBuilder.AddColumn<string>("InterviewProvider", "ProjectApplications", "nvarchar(12)", maxLength: 12, nullable: true);
        migrationBuilder.AddColumn<string>("InterviewUrl", "ProjectApplications", "nvarchar(2048)", maxLength: 2048, nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("InterviewAt", "ProjectApplications");
        migrationBuilder.DropColumn("InterviewProvider", "ProjectApplications");
        migrationBuilder.DropColumn("InterviewUrl", "ProjectApplications");
    }
}
