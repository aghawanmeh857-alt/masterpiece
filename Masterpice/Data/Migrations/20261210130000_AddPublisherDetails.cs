using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Masterpice.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261210130000_AddPublisherDetails")]
public sealed class AddPublisherDetails : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var table in new[] { "Projects", "Jobs", "Internships" })
            migrationBuilder.AddColumn<string>("PublisherDetails", table, type: "nvarchar(max)", nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var table in new[] { "Projects", "Jobs", "Internships" })
            migrationBuilder.DropColumn("PublisherDetails", table);
    }
}
