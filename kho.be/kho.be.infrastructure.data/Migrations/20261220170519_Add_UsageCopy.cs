using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_UsageCopy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UsageCopy",
                schema: "sudung",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequestId = table.Column<int>(type: "int", nullable: false),
                    RequestItemId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    DocumentId = table.Column<int>(type: "int", nullable: true),
                    DossierId = table.Column<int>(type: "int", nullable: false),
                    ObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SignedObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PackageObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AuthNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SigningBatchId = table.Column<int>(type: "int", nullable: true),
                    SignedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    SignedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IssuedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    IssuedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DownloadUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PurgeDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PurgedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DownloadCount = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ErrorText = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_UsageCopy", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UsageCopy",
                schema: "sudung",
                table: "UsageCopy",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_UsageCopy_AuthNo",
                schema: "sudung",
                table: "UsageCopy",
                column: "AuthNo",
                unique: true,
                filter: "[AuthNo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UsageCopy_RequestId",
                schema: "sudung",
                table: "UsageCopy",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_UsageCopy_RequestItemId",
                schema: "sudung",
                table: "UsageCopy",
                column: "RequestItemId");

            migrationBuilder.CreateIndex(
                name: "IX_UsageCopy_Status",
                schema: "sudung",
                table: "UsageCopy",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UsageCopy",
                schema: "sudung");
        }
    }
}
