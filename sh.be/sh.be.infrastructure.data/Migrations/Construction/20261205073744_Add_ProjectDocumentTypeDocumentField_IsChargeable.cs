using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sh.be.infrastructure.data.Migrations.Construction
{
    /// <inheritdoc />
    public partial class Add_ProjectDocumentTypeDocumentField_IsChargeable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsChargeable",
                schema: "construction",
                table: "ProjectDocumentTypeDocumentField",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // Điền cờ cho mọi dòng sẵn có, kể cả dòng đã xoá mềm, bằng cờ hiện tại của trường để số liệu không đổi lúc chuyển
            migrationBuilder.Sql(@"
UPDATE pf SET pf.IsChargeable = f.IsChargeable
FROM [construction].[ProjectDocumentTypeDocumentField] pf
JOIN [construction].[DocumentField] f ON f.Id = pf.DocumentFieldId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsChargeable",
                schema: "construction",
                table: "ProjectDocumentTypeDocumentField");
        }
    }
}
