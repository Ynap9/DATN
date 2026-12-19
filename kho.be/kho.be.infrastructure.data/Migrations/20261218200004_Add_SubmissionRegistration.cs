using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_SubmissionRegistration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "thunop");

            migrationBuilder.CreateTable(
                name: "SubmissionCatalogItem",
                schema: "thunop",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegistrationId = table.Column<int>(type: "int", nullable: false),
                    OrderNo = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    StartDate = table.Column<DateTime>(type: "date", nullable: true),
                    EndDate = table.Column<DateTime>(type: "date", nullable: true),
                    PageCount = table.Column<int>(type: "int", nullable: true),
                    AccessMode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    DocumentCount = table.Column<int>(type: "int", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ReviewComment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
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
                    table.PrimaryKey("PK_SubmissionCatalogItem", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SubmissionRegistration",
                schema: "thunop",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    YearSequence = table.Column<int>(type: "int", nullable: true),
                    Year = table.Column<int>(type: "int", nullable: true),
                    SubmissionSymbol = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    AgencyId = table.Column<int>(type: "int", nullable: false),
                    SubmissionNo = table.Column<int>(type: "int", nullable: true),
                    FondsId = table.Column<int>(type: "int", nullable: true),
                    ProposedFondsName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PaperStatus = table.Column<int>(type: "int", nullable: true),
                    PaperNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ContentSummary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    TotalSize = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CatalogType = table.Column<int>(type: "int", nullable: false),
                    ExpectedSubmitDate = table.Column<DateTime>(type: "date", nullable: true),
                    SubmitMethod = table.Column<int>(type: "int", nullable: true),
                    ContactName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ContactTitle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ContactPhone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ContactEmail = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SpecialNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ClassificationType = table.Column<int>(type: "int", nullable: true),
                    CurrentArchiveYear = table.Column<int>(type: "int", nullable: false),
                    DigitizationProject = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RequestLetterObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RequestLetterFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    FirstSubmittedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResponseDeadline = table.Column<DateTime>(type: "date", nullable: true),
                    LateRegistration = table.Column<bool>(type: "bit", nullable: false),
                    ReviewNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    AgreedRequirement = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AgreedMethod = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AgreedFromDate = table.Column<DateTime>(type: "date", nullable: true),
                    AgreedToDate = table.Column<DateTime>(type: "date", nullable: true),
                    RejectReason = table.Column<int>(type: "int", nullable: true),
                    RejectNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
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
                    table.PrimaryKey("PK_SubmissionRegistration", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SubmissionStatusHistory",
                schema: "thunop",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RefType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    RefId = table.Column<int>(type: "int", nullable: false),
                    FromStatus = table.Column<int>(type: "int", nullable: true),
                    ToStatus = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubmissionStatusHistory", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionCatalogItem_RegistrationId_OrderNo",
                schema: "thunop",
                table: "SubmissionCatalogItem",
                columns: new[] { "RegistrationId", "OrderNo" });

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionRegistration_AgencyId",
                schema: "thunop",
                table: "SubmissionRegistration",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionRegistration_Code",
                schema: "thunop",
                table: "SubmissionRegistration",
                column: "Code",
                unique: true,
                filter: "[Code] IS NOT NULL AND [Deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionRegistration_Status",
                schema: "thunop",
                table: "SubmissionRegistration",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionStatusHistory_RefType_RefId",
                schema: "thunop",
                table: "SubmissionStatusHistory",
                columns: new[] { "RefType", "RefId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SubmissionCatalogItem",
                schema: "thunop");

            migrationBuilder.DropTable(
                name: "SubmissionRegistration",
                schema: "thunop");

            migrationBuilder.DropTable(
                name: "SubmissionStatusHistory",
                schema: "thunop");
        }
    }
}
