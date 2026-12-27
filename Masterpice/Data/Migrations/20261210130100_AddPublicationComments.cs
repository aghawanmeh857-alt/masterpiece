using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Masterpice.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261210130100_AddPublicationComments")]
public sealed class AddPublicationComments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PublicationComments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                PublicationId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                AuthorName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Text = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PublicationComments", row => row.Id);
                table.ForeignKey("FK_PublicationComments_AspNetUsers_UserId", row => row.UserId,
                    "AspNetUsers", "Id");
            });
        migrationBuilder.CreateIndex("IX_PublicationComments_Kind_PublicationId_Id", "PublicationComments",
            new[] { "Kind", "PublicationId", "Id" });
        migrationBuilder.CreateIndex("IX_PublicationComments_UserId", "PublicationComments", "UserId");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable("PublicationComments");
}
