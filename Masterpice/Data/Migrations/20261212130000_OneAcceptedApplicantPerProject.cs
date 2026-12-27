using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Masterpice.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261212130000_OneAcceptedApplicantPerProject")]
public sealed class OneAcceptedApplicantPerProject : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.CreateIndex(name: "IX_ProjectApplications_SingleAccepted",
            table: "ProjectApplications", column: "ProjectId", unique: true, filter: "[Status] = 'Accepted'");

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropIndex(name: "IX_ProjectApplications_SingleAccepted", table: "ProjectApplications");
}
