using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masterpice.Data.Migrations
{
    /// <inheritdoc />
    public partial class CompanyCommercialRegister : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CommercialRegisterFile",
                table: "CompanyRegistrationRequests",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CommercialRegisterName",
                table: "CompanyRegistrationRequests",
                type: "nvarchar(180)",
                maxLength: 180,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CommercialRegisterSize",
                table: "CompanyRegistrationRequests",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CommercialRegisterFile",
                table: "CompanyRegistrationRequests");

            migrationBuilder.DropColumn(
                name: "CommercialRegisterName",
                table: "CompanyRegistrationRequests");

            migrationBuilder.DropColumn(
                name: "CommercialRegisterSize",
                table: "CompanyRegistrationRequests");
        }
    }
}
