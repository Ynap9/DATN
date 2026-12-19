using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_IntegrityCheck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IntegrityCheckError",
                schema: "baoquan",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RunId = table.Column<int>(type: "int", nullable: false),
                    DossierId = table.Column<int>(type: "int", nullable: false),
                    DocumentId = table.Column<int>(type: "int", nullable: true),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    ObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Message = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    FixStatus = table.Column<int>(type: "int", nullable: false),
                    FixNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    FixedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FixedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntegrityCheckError", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IntegrityCheckPlan",
                schema: "baoquan",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Year = table.Column<int>(type: "int", nullable: false),
                    FondsIds = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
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
                    table.PrimaryKey("PK_IntegrityCheckPlan", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IntegrityCheckRun",
                schema: "baoquan",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlanId = table.Column<int>(type: "int", nullable: false),
                    FondsId = table.Column<int>(type: "int", nullable: false),
                    Device = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    BackgroundTaskId = table.Column<int>(type: "int", nullable: true),
                    StartedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinishedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DossierCount = table.Column<int>(type: "int", nullable: false),
                    DocumentCount = table.Column<int>(type: "int", nullable: false),
                    ErrorCount = table.Column<int>(type: "int", nullable: false),
                    LastDossierId = table.Column<int>(type: "int", nullable: true),
                    Proposal = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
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
                    table.PrimaryKey("PK_IntegrityCheckRun", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IntegrityCheckError_RunId_Kind",
                schema: "baoquan",
                table: "IntegrityCheckError",
                columns: new[] { "RunId", "Kind" });

            migrationBuilder.CreateIndex(
                name: "IX_IntegrityCheckPlan",
                schema: "baoquan",
                table: "IntegrityCheckPlan",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_IntegrityCheckPlan_Year",
                schema: "baoquan",
                table: "IntegrityCheckPlan",
                column: "Year",
                unique: true,
                filter: "[Deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_IntegrityCheckRun",
                schema: "baoquan",
                table: "IntegrityCheckRun",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_IntegrityCheckRun_FondsId_Status",
                schema: "baoquan",
                table: "IntegrityCheckRun",
                columns: new[] { "FondsId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_IntegrityCheckRun_PlanId",
                schema: "baoquan",
                table: "IntegrityCheckRun",
                column: "PlanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IntegrityCheckError",
                schema: "baoquan");

            migrationBuilder.DropTable(
                name: "IntegrityCheckPlan",
                schema: "baoquan");

            migrationBuilder.DropTable(
                name: "IntegrityCheckRun",
                schema: "baoquan");
        }
    }
}
