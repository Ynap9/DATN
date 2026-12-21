using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_DisposalProposal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DisposalProposal",
                schema: "huy",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ListYear = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ProposedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ProposedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AppraisedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    AppraisedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AppraisalOpinion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ReturnReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DecisionNo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DecisionDate = table.Column<DateTime>(type: "date", nullable: true),
                    DecisionSigner = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DecisionObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ExecutedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ExecutedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BackgroundTaskId = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("PK_DisposalProposal", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DisposalProposalItem",
                schema: "huy",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProposalId = table.Column<int>(type: "int", nullable: false),
                    ListItemId = table.Column<int>(type: "int", nullable: false),
                    DossierId = table.Column<int>(type: "int", nullable: false),
                    DocumentId = table.Column<int>(type: "int", nullable: true),
                    WarningAcknowledged = table.Column<bool>(type: "bit", nullable: false),
                    AppraisalResult = table.Column<int>(type: "int", nullable: true),
                    AppraisalNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ExecuteStatus = table.Column<int>(type: "int", nullable: true),
                    ExecuteError = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ExecutedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DisposalProposalItem", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DisposalProposal_Code",
                schema: "huy",
                table: "DisposalProposal",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DisposalProposal_Status",
                schema: "huy",
                table: "DisposalProposal",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_DisposalProposalItem_ListItemId",
                schema: "huy",
                table: "DisposalProposalItem",
                column: "ListItemId");

            migrationBuilder.CreateIndex(
                name: "IX_DisposalProposalItem_ProposalId_ListItemId",
                schema: "huy",
                table: "DisposalProposalItem",
                columns: new[] { "ProposalId", "ListItemId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DisposalProposal",
                schema: "huy");

            migrationBuilder.DropTable(
                name: "DisposalProposalItem",
                schema: "huy");
        }
    }
}
