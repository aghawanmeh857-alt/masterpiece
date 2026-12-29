using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masterpice.Data.Migrations
{
    /// <inheritdoc />
    public partial class OpportunityInterviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "InterviewAt",
                table: "JobApplications",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InterviewProvider",
                table: "JobApplications",
                type: "nvarchar(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InterviewUrl",
                table: "JobApplications",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ProposedInterviewAt",
                table: "JobApplications",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "InterviewAt",
                table: "InternshipApplications",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InterviewProvider",
                table: "InternshipApplications",
                type: "nvarchar(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InterviewUrl",
                table: "InternshipApplications",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ProposedInterviewAt",
                table: "InternshipApplications",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InterviewAt",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "InterviewProvider",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "InterviewUrl",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "ProposedInterviewAt",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "InterviewAt",
                table: "InternshipApplications");

            migrationBuilder.DropColumn(
                name: "InterviewProvider",
                table: "InternshipApplications");

            migrationBuilder.DropColumn(
                name: "InterviewUrl",
                table: "InternshipApplications");

            migrationBuilder.DropColumn(
                name: "ProposedInterviewAt",
                table: "InternshipApplications");
        }
    }
}
