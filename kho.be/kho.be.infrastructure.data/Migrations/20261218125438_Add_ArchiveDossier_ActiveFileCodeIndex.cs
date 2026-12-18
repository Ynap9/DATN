using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_ArchiveDossier_ActiveFileCodeIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_ArchiveDossier_FileCode_Active",
                schema: "baoquan",
                table: "ArchiveDossier",
                column: "FileCode",
                unique: true,
                filter: "[Status] = 1 AND [Deleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ArchiveDossier_FileCode_Active",
                schema: "baoquan",
                table: "ArchiveDossier");
        }
    }
}
