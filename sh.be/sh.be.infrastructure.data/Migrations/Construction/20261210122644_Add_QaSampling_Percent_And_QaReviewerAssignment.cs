using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sh.be.infrastructure.data.Migrations.Construction
{
    /// <inheritdoc />
    public partial class Add_QaSampling_Percent_And_QaReviewerAssignment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SampleSize",
                schema: "construction",
                table: "QaSamplingConfig");

            migrationBuilder.AddColumn<bool>(
                name: "IsAutoPassed",
                schema: "construction",
                table: "SubmissionQaLog",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "DataTicketId",
                schema: "construction",
                table: "QaTicket",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SamplePercent",
                schema: "construction",
                table: "QaTicket",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsEnabled",
                schema: "construction",
                table: "QaSamplingConfig",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "SamplePercent",
                schema: "construction",
                table: "QaSamplingConfig",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 30m);

            migrationBuilder.CreateTable(
                name: "QaReviewerAssignment",
                schema: "operation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    DocumentTypeId = table.Column<int>(type: "int", nullable: false),
                    DataUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    QaUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "getdate()"),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QaReviewerAssignment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QaReviewerAssignment_DocumentType_DocumentTypeId",
                        column: x => x.DocumentTypeId,
                        principalSchema: "construction",
                        principalTable: "DocumentType",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QaReviewerAssignment_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "construction",
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QaTicket_DataTicketId",
                schema: "construction",
                table: "QaTicket",
                column: "DataTicketId");

            migrationBuilder.CreateIndex(
                name: "IX_QaReviewerAssignment_DocumentTypeId",
                schema: "operation",
                table: "QaReviewerAssignment",
                column: "DocumentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_QaReviewerAssignment_ProjectId_DocumentTypeId_DataUserId",
                schema: "operation",
                table: "QaReviewerAssignment",
                columns: new[] { "ProjectId", "DocumentTypeId", "DataUserId" },
                unique: true,
                filter: "[Deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_QaReviewerAssignment_ProjectId_DocumentTypeId_QaUserId",
                schema: "operation",
                table: "QaReviewerAssignment",
                columns: new[] { "ProjectId", "DocumentTypeId", "QaUserId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QaReviewerAssignment",
                schema: "operation");

            migrationBuilder.DropIndex(
                name: "IX_QaTicket_DataTicketId",
                schema: "construction",
                table: "QaTicket");

            migrationBuilder.DropColumn(
                name: "IsAutoPassed",
                schema: "construction",
                table: "SubmissionQaLog");

            migrationBuilder.DropColumn(
                name: "DataTicketId",
                schema: "construction",
                table: "QaTicket");

            migrationBuilder.DropColumn(
                name: "SamplePercent",
                schema: "construction",
                table: "QaTicket");

            migrationBuilder.DropColumn(
                name: "IsEnabled",
                schema: "construction",
                table: "QaSamplingConfig");

            migrationBuilder.DropColumn(
                name: "SamplePercent",
                schema: "construction",
                table: "QaSamplingConfig");

            migrationBuilder.AddColumn<int>(
                name: "SampleSize",
                schema: "construction",
                table: "QaSamplingConfig",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
