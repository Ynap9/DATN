using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_DisposalList : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "huy");

            migrationBuilder.CreateTable(
                name: "DisposalListItem",
                schema: "huy",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ListYear = table.Column<int>(type: "int", nullable: false),
                    DossierId = table.Column<int>(type: "int", nullable: false),
                    DocumentId = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<int>(type: "int", nullable: false),
                    ReasonText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    HandledBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    HandledDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    HandleNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_DisposalListItem", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DisposalListItem_ListYear_Status",
                schema: "huy",
                table: "DisposalListItem",
                columns: new[] { "ListYear", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_DisposalListItem_Open",
                schema: "huy",
                table: "DisposalListItem",
                columns: new[] { "DossierId", "DocumentId" },
                unique: true,
                filter: "[Status] = 1 AND [Deleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DisposalListItem",
                schema: "huy");
        }
    }
}
