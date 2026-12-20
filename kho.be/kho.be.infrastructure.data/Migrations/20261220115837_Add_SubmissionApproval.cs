using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_SubmissionApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApprovedBy",
                schema: "thunop",
                table: "SubmissionRegistration",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedDate",
                schema: "thunop",
                table: "SubmissionRegistration",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DecisionDate",
                schema: "thunop",
                table: "SubmissionRegistration",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DecisionNo",
                schema: "thunop",
                table: "SubmissionRegistration",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReturnObjectKey",
                schema: "thunop",
                table: "SubmissionRegistration",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SubmissionMinutes",
                schema: "thunop",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegistrationId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    ObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SignedObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SignedByAgencyObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SigningBatchId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    InputJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "getdate()"),
                    ModifiedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubmissionMinutes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionMinutes_RegistrationId",
                schema: "thunop",
                table: "SubmissionMinutes",
                column: "RegistrationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SubmissionMinutes",
                schema: "thunop");

            migrationBuilder.DropColumn(
                name: "ApprovedBy",
                schema: "thunop",
                table: "SubmissionRegistration");

            migrationBuilder.DropColumn(
                name: "ApprovedDate",
                schema: "thunop",
                table: "SubmissionRegistration");

            migrationBuilder.DropColumn(
                name: "DecisionDate",
                schema: "thunop",
                table: "SubmissionRegistration");

            migrationBuilder.DropColumn(
                name: "DecisionNo",
                schema: "thunop",
                table: "SubmissionRegistration");

            migrationBuilder.DropColumn(
                name: "ReturnObjectKey",
                schema: "thunop",
                table: "SubmissionRegistration");
        }
    }
}
