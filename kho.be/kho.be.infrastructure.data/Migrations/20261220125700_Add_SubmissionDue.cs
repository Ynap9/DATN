using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_SubmissionDue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ReportedDate",
                schema: "thunop",
                table: "SubmissionRegistration",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastDueRemindedDate",
                schema: "danhmuc",
                table: "Agency",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReportedDate",
                schema: "thunop",
                table: "SubmissionRegistration");

            migrationBuilder.DropColumn(
                name: "LastDueRemindedDate",
                schema: "danhmuc",
                table: "Agency");
        }
    }
}
