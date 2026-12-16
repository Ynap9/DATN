using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class AddDongGoi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "donggoi");

            migrationBuilder.CreateTable(
                name: "PackageCodeValue",
                schema: "donggoi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodeGroup = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_PackageCodeValue", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PackageDocument",
                schema: "donggoi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    DossierId = table.Column<int>(type: "int", nullable: true),
                    FileRole = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MetadataType = table.Column<int>(type: "int", nullable: true),
                    RelativePath = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Extension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MimeType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    DocKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsSigned = table.Column<bool>(type: "bit", nullable: false),
                    PdfAPart = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    PageCount = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("PK_PackageDocument", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PackageDossier",
                schema: "donggoi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    ExcelDocumentId = table.Column<int>(type: "int", nullable: false),
                    PackageCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowIndex = table.Column<int>(type: "int", nullable: false),
                    FolderName = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ErrorSummary = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    DocumentCount = table.Column<int>(type: "int", nullable: false),
                    PackageObjid = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PackageObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PackageFileName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PackageSize = table.Column<long>(type: "bigint", nullable: true),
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
                    table.PrimaryKey("PK_PackageDossier", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PackageSchema",
                schema: "donggoi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PackageType = table.Column<int>(type: "int", nullable: false),
                    MetadataType = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(31)", maxLength: 31, nullable: false),
                    XsdFileName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MetadataFilePrefix = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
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
                    table.PrimaryKey("PK_PackageSchema", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PackageSchemaField",
                schema: "donggoi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PackageSchemaId = table.Column<int>(type: "int", nullable: false),
                    ElementName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DataType = table.Column<int>(type: "int", nullable: false),
                    MaxLength = table.Column<int>(type: "int", nullable: true),
                    Requirement = table.Column<int>(type: "int", nullable: false),
                    ConditionElement = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ConditionValues = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CodeGroup = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AllowMultipleValues = table.Column<bool>(type: "bit", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_PackageSchemaField", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PackageSession",
                schema: "donggoi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PackageType = table.Column<int>(type: "int", nullable: false),
                    MetadataTypes = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RootFolderName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TotalDocument = table.Column<int>(type: "int", nullable: false),
                    DoneDocument = table.Column<int>(type: "int", nullable: false),
                    ErrorDocument = table.Column<int>(type: "int", nullable: false),
                    WarningDocument = table.Column<int>(type: "int", nullable: false),
                    StartedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinishedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FailReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    MatchReport = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ExpiredDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BuildStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    BuildTotal = table.Column<int>(type: "int", nullable: false),
                    BuildDone = table.Column<int>(type: "int", nullable: false),
                    BuildFailReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    FondsCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BuiltBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ArchiveCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ArchiveName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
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
                    table.PrimaryKey("PK_PackageSession", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PackageCodeValue",
                schema: "donggoi",
                table: "PackageCodeValue",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_PackageCodeValue_CodeGroup_Code",
                schema: "donggoi",
                table: "PackageCodeValue",
                columns: new[] { "CodeGroup", "Code" },
                unique: true,
                filter: "[Deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PackageDocument",
                schema: "donggoi",
                table: "PackageDocument",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_PackageDocument_SessionId",
                schema: "donggoi",
                table: "PackageDocument",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_PackageDossier",
                schema: "donggoi",
                table: "PackageDossier",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_PackageDossier_SessionId",
                schema: "donggoi",
                table: "PackageDossier",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_PackageSchema",
                schema: "donggoi",
                table: "PackageSchema",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_PackageSchema_PackageType_MetadataType",
                schema: "donggoi",
                table: "PackageSchema",
                columns: new[] { "PackageType", "MetadataType" },
                unique: true,
                filter: "[Deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PackageSchemaField",
                schema: "donggoi",
                table: "PackageSchemaField",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_PackageSchemaField_PackageSchemaId_ElementName",
                schema: "donggoi",
                table: "PackageSchemaField",
                columns: new[] { "PackageSchemaId", "ElementName" },
                unique: true,
                filter: "[Deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PackageSchemaField_PackageSchemaId_SortOrder",
                schema: "donggoi",
                table: "PackageSchemaField",
                columns: new[] { "PackageSchemaId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_PackageSession",
                schema: "donggoi",
                table: "PackageSession",
                column: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PackageCodeValue",
                schema: "donggoi");

            migrationBuilder.DropTable(
                name: "PackageDocument",
                schema: "donggoi");

            migrationBuilder.DropTable(
                name: "PackageDossier",
                schema: "donggoi");

            migrationBuilder.DropTable(
                name: "PackageSchema",
                schema: "donggoi");

            migrationBuilder.DropTable(
                name: "PackageSchemaField",
                schema: "donggoi");

            migrationBuilder.DropTable(
                name: "PackageSession",
                schema: "donggoi");
        }
    }
}
