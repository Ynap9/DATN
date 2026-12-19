using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_SubmissionDocumentReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovalDeadline",
                schema: "thunop",
                table: "SubmissionRegistration",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceivedBy",
                schema: "thunop",
                table: "SubmissionRegistration",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReceivedDate",
                schema: "thunop",
                table: "SubmissionRegistration",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReportJson",
                schema: "thunop",
                table: "SubmissionRegistration",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SubmittedForApprovalDate",
                schema: "thunop",
                table: "SubmissionRegistration",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DuplicateDecision",
                schema: "baoquan",
                table: "ArchiveDossier",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SubmissionDocumentReview",
                schema: "thunop",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DossierId = table.Column<int>(type: "int", nullable: false),
                    DocumentId = table.Column<int>(type: "int", nullable: true),
                    Result = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ReviewedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                    table.PrimaryKey("PK_SubmissionDocumentReview", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionDocumentReview_DossierId_DocumentId",
                schema: "thunop",
                table: "SubmissionDocumentReview",
                columns: new[] { "DossierId", "DocumentId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SubmissionDocumentReview",
                schema: "thunop");

            migrationBuilder.DropColumn(
                name: "ApprovalDeadline",
                schema: "thunop",
                table: "SubmissionRegistration");

            migrationBuilder.DropColumn(
                name: "ReceivedBy",
                schema: "thunop",
                table: "SubmissionRegistration");

            migrationBuilder.DropColumn(
                name: "ReceivedDate",
                schema: "thunop",
                table: "SubmissionRegistration");

            migrationBuilder.DropColumn(
                name: "ReportJson",
                schema: "thunop",
                table: "SubmissionRegistration");

            migrationBuilder.DropColumn(
                name: "SubmittedForApprovalDate",
                schema: "thunop",
                table: "SubmissionRegistration");

            migrationBuilder.DropColumn(
                name: "DuplicateDecision",
                schema: "baoquan",
                table: "ArchiveDossier");
        }
    }
}
