using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Masterpice.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261210120000_AddCompanyRegistrationRequests")]
public sealed class AddCompanyRegistrationRequests : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CompanyRegistrationRequests",
            columns: table => new
            {
                Id = table.Column<int>(nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                Email = table.Column<string>(maxLength: 256, nullable: false),
                NormalizedEmail = table.Column<string>(maxLength: 256, nullable: false),
                CompanyName = table.Column<string>(maxLength: 200, nullable: false),
                PasswordHash = table.Column<string>(nullable: true),
                RequestedAt = table.Column<DateTime>(nullable: false),
                ApprovedAt = table.Column<DateTime>(nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_CompanyRegistrationRequests", row => row.Id));
        migrationBuilder.CreateIndex("IX_CompanyRegistrationRequests_NormalizedEmail",
            "CompanyRegistrationRequests", "NormalizedEmail", unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable("CompanyRegistrationRequests");
}
