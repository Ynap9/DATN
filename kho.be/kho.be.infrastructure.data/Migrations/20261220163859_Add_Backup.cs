using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_Backup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BackupIncident",
                schema: "baoquan",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OccurredDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CauseType = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Isolation = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Scope = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Device = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RestoreRunId = table.Column<int>(type: "int", nullable: true),
                    BackgroundTaskId = table.Column<int>(type: "int", nullable: true),
                    RestoredBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    RestoredDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RestoredFileCount = table.Column<int>(type: "int", nullable: false),
                    FailedFileCount = table.Column<int>(type: "int", nullable: false),
                    RestoreDetailJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CheckResult = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Result = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    DatabaseRestoredBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    DatabaseRestoredDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DatabaseRestoreResult = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_BackupIncident", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BackupRun",
                schema: "baoquan",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Trigger = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    BackgroundTaskId = table.Column<int>(type: "int", nullable: true),
                    StartedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinishedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    HeartbeatDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ObjectCount = table.Column<int>(type: "int", nullable: false),
                    TotalBytes = table.Column<long>(type: "bigint", nullable: false),
                    BackupPrefix = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true),
                    DatabaseFileKey = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true),
                    DatabaseBytes = table.Column<long>(type: "bigint", nullable: true),
                    ManifestKey = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true),
                    BaseRunId = table.Column<int>(type: "int", nullable: true),
                    StorageMediumId = table.Column<int>(type: "int", nullable: true),
                    CheckNote = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ErrorText = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ProposedFix = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Location = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Result = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    PurgedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                    table.PrimaryKey("PK_BackupRun", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BackupIncident_Status",
                schema: "baoquan",
                table: "BackupIncident",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_BackupRun_Kind_Status_StartedDate",
                schema: "baoquan",
                table: "BackupRun",
                columns: new[] { "Kind", "Status", "StartedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_BackupRun_Running",
                schema: "baoquan",
                table: "BackupRun",
                column: "Status",
                unique: true,
                filter: "[Status] = 1 AND [Deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_BackupRun_Status",
                schema: "baoquan",
                table: "BackupRun",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BackupIncident",
                schema: "baoquan");

            migrationBuilder.DropTable(
                name: "BackupRun",
                schema: "baoquan");
        }
    }
}
