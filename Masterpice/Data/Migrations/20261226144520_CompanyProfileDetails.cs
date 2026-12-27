using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masterpice.Data.Migrations
{
    /// <inheritdoc />
    public partial class CompanyProfileDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "CompanyRegistrationRequests",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactPerson",
                table: "CompanyRegistrationRequests",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "CompanyRegistrationRequests",
                type: "nvarchar(1200)",
                maxLength: 1200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Industry",
                table: "CompanyRegistrationRequests",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "CompanyRegistrationRequests",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WebsiteUrl",
                table: "CompanyRegistrationRequests",
                type: "nvarchar(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactPerson",
                table: "Companies",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Industry",
                table: "Companies",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Address",
                table: "CompanyRegistrationRequests");

            migrationBuilder.DropColumn(
                name: "ContactPerson",
                table: "CompanyRegistrationRequests");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "CompanyRegistrationRequests");

            migrationBuilder.DropColumn(
                name: "Industry",
                table: "CompanyRegistrationRequests");

            migrationBuilder.DropColumn(
                name: "Phone",
                table: "CompanyRegistrationRequests");

            migrationBuilder.DropColumn(
                name: "WebsiteUrl",
                table: "CompanyRegistrationRequests");

            migrationBuilder.DropColumn(
                name: "ContactPerson",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Industry",
                table: "Companies");
        }
    }
}
