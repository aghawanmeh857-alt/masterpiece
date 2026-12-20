using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Masterpice.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261210130200_AddMemberProfiles")]
public sealed class AddMemberProfiles : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "MemberProfiles",
            columns: table => new
            {
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Profession = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                Location = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                Bio = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                Skills = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                PortfolioUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                Experience = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                Availability = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                ProjectUpdates = table.Column<bool>(type: "bit", nullable: false),
                CourseUpdates = table.Column<bool>(type: "bit", nullable: false),
                CommunityUpdates = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MemberProfiles", row => row.UserId);
                table.ForeignKey("FK_MemberProfiles_AspNetUsers_UserId", row => row.UserId, "AspNetUsers", "Id");
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("MemberProfiles");
}
