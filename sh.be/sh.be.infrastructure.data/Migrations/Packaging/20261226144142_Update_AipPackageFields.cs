using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sh.be.infrastructure.data.Migrations.Packaging
{
    /// <inheritdoc />
    public partial class Update_AipPackageFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Trường của gói AIP hồ sơ, AIP tài liệu (cấp gói và văn bản) bỏ hết để SeedPackaging nạp lại bộ mới lúc khởi động,
            // vì phần nạp chỉ thêm trường còn thiếu, không sửa hay bỏ trường cũ
            migrationBuilder.Sql("""
                UPDATE f SET f.[Deleted] = 1, f.[DeletedDate] = GETDATE(), f.[DeletedBy] = N'system'
                FROM [packaging].[PackageSchemaField] f
                JOIN [packaging].[PackageSchema] s ON s.[Id] = f.[PackageSchemaId]
                WHERE s.[PackageType] IN (1, 2) AND s.[MetadataType] IN (1, 2) AND f.[Deleted] = 0
                """);
            // Mã lưu trữ không còn ghép mã cơ quan lưu trữ ở đầu
            migrationBuilder.Sql("""
                UPDATE [packaging].[PackageSchemaField]
                SET [Description] = REPLACE([Description], N'Mã cơ quan lưu trữ + ', N'')
                WHERE [Deleted] = 0 AND [Description] LIKE N'Mã cơ quan lưu trữ + %'
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE f SET f.[Deleted] = 1, f.[DeletedDate] = GETDATE(), f.[DeletedBy] = N'system'
                FROM [packaging].[PackageSchemaField] f
                JOIN [packaging].[PackageSchema] s ON s.[Id] = f.[PackageSchemaId]
                WHERE s.[PackageType] IN (1, 2) AND s.[MetadataType] IN (1, 2) AND f.[Deleted] = 0
                """);
        }
    }
}
