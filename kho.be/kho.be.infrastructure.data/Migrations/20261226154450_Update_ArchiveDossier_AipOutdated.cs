using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Update_ArchiveDossier_AipOutdated : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Gói AIP dựng trước khi có niêm phong còn cấu trúc cũ nên phải dựng lại
            migrationBuilder.Sql("""
                UPDATE [baoquan].[ArchiveDossier] SET [AipOutdated] = 1
                WHERE [AipObjectKey] IS NOT NULL AND [AipSealedDate] IS NULL
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
