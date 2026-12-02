using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sh.be.infrastructure.data.Migrations.Construction
{
    /// <inheritdoc />
    public partial class Add_Submission_SignedFile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "SignedDate",
                schema: "construction",
                table: "Submission",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SignedObjectKey",
                schema: "construction",
                table: "Submission",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SigningBatchId",
                schema: "construction",
                table: "Submission",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SignedDate",
                schema: "construction",
                table: "Submission");

            migrationBuilder.DropColumn(
                name: "SignedObjectKey",
                schema: "construction",
                table: "Submission");

            migrationBuilder.DropColumn(
                name: "SigningBatchId",
                schema: "construction",
                table: "Submission");
        }
    }
}
