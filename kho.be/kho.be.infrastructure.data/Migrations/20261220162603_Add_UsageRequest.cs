using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_UsageRequest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UsageRequest",
                schema: "sudung",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ReaderUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ResearchTopic = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    EvidenceObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EvidenceFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    DeliveryMethod = table.Column<int>(type: "int", nullable: false),
                    DeliveryAddress = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ReceivedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Deadline = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReadUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PaidConfirmedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    PaidConfirmedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                    table.PrimaryKey("PK_UsageRequest", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UsageRequestItem",
                schema: "sudung",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequestId = table.Column<int>(type: "int", nullable: false),
                    DossierId = table.Column<int>(type: "int", nullable: false),
                    DocumentId = table.Column<int>(type: "int", nullable: true),
                    FromPage = table.Column<int>(type: "int", nullable: true),
                    ToPage = table.Column<int>(type: "int", nullable: true),
                    CopyFormat = table.Column<int>(type: "int", nullable: true),
                    AuthType = table.Column<int>(type: "int", nullable: true),
                    ModeSnapshot = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ReviewOpinion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RejectReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ReviewedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StateSubmittedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StateOpinion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    StateBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    StateDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BatchNo = table.Column<int>(type: "int", nullable: true),
                    ApprovedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ApprovedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                    table.PrimaryKey("PK_UsageRequestItem", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UsageRequest",
                schema: "sudung",
                table: "UsageRequest",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_UsageRequest_Code",
                schema: "sudung",
                table: "UsageRequest",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsageRequest_ReaderUserId",
                schema: "sudung",
                table: "UsageRequest",
                column: "ReaderUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UsageRequest_Status",
                schema: "sudung",
                table: "UsageRequest",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_UsageRequestItem",
                schema: "sudung",
                table: "UsageRequestItem",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_UsageRequestItem_DossierId",
                schema: "sudung",
                table: "UsageRequestItem",
                column: "DossierId");

            migrationBuilder.CreateIndex(
                name: "IX_UsageRequestItem_RequestId",
                schema: "sudung",
                table: "UsageRequestItem",
                column: "RequestId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UsageRequest",
                schema: "sudung");

            migrationBuilder.DropTable(
                name: "UsageRequestItem",
                schema: "sudung");
        }
    }
}
