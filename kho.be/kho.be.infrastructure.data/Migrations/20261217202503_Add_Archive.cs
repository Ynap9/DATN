using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_Archive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Accession",
                schema: "baoquan",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FondsId = table.Column<int>(type: "int", nullable: false),
                    AgencyId = table.Column<int>(type: "int", nullable: false),
                    AccessionNo = table.Column<int>(type: "int", nullable: true),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    BackgroundTaskId = table.Column<int>(type: "int", nullable: true),
                    PackageCount = table.Column<int>(type: "int", nullable: false),
                    DossierCount = table.Column<int>(type: "int", nullable: false),
                    DocumentCount = table.Column<int>(type: "int", nullable: false),
                    PendingDuplicateCount = table.Column<int>(type: "int", nullable: false),
                    SkippedCount = table.Column<int>(type: "int", nullable: false),
                    FailedPackageCount = table.Column<int>(type: "int", nullable: false),
                    TotalSize = table.Column<long>(type: "bigint", nullable: false),
                    ResultJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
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
                    table.PrimaryKey("PK_Accession", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AccessionPackage",
                schema: "baoquan",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccessionId = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Size = table.Column<long>(type: "bigint", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    DossierId = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("PK_AccessionPackage", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ArchiveDocument",
                schema: "baoquan",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DossierId = table.Column<int>(type: "int", nullable: false),
                    FondsId = table.Column<int>(type: "int", nullable: false),
                    DocumentTypeId = table.Column<int>(type: "int", nullable: false),
                    DocId = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    OrderNo = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Warning = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_ArchiveDocument", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ArchiveDocumentData",
                schema: "baoquan",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    FieldId = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ShortValue = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    DateValue = table.Column<DateTime>(type: "date", nullable: true),
                    NumberValue = table.Column<decimal>(type: "decimal(18,4)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArchiveDocumentData", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ArchiveDossier",
                schema: "baoquan",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FondsId = table.Column<int>(type: "int", nullable: false),
                    GroupId = table.Column<int>(type: "int", nullable: false),
                    AccessionId = table.Column<int>(type: "int", nullable: false),
                    AgencyId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    FileCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Maintenance = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Mode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Language = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StartDate = table.Column<DateTime>(type: "date", nullable: true),
                    EndDate = table.Column<DateTime>(type: "date", nullable: true),
                    Keyword = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TotalDoc = table.Column<int>(type: "int", nullable: false),
                    NumberOfPaper = table.Column<int>(type: "int", nullable: true),
                    NumberOfPage = table.Column<int>(type: "int", nullable: false),
                    Format = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    InforSign = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ConfidenceLevel = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    PaperFileCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RiskRecovery = table.Column<bool>(type: "bit", nullable: false),
                    RiskRecoveryStatus = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ExpiryYear = table.Column<int>(type: "int", nullable: true),
                    DuplicateOfId = table.Column<int>(type: "int", nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DecidedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DecidedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AipObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AipObjid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AipBuiltDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AipOutdated = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_ArchiveDossier", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Accession",
                schema: "baoquan",
                table: "Accession",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Accession_AgencyId_AccessionNo",
                schema: "baoquan",
                table: "Accession",
                columns: new[] { "AgencyId", "AccessionNo" },
                unique: true,
                filter: "[AccessionNo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Accession_FondsId",
                schema: "baoquan",
                table: "Accession",
                column: "FondsId");

            migrationBuilder.CreateIndex(
                name: "IX_Accession_RequestId",
                schema: "baoquan",
                table: "Accession",
                column: "RequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccessionPackage",
                schema: "baoquan",
                table: "AccessionPackage",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_AccessionPackage_AccessionId",
                schema: "baoquan",
                table: "AccessionPackage",
                column: "AccessionId");

            migrationBuilder.CreateIndex(
                name: "IX_ArchiveDocument",
                schema: "baoquan",
                table: "ArchiveDocument",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_ArchiveDocument_DocId",
                schema: "baoquan",
                table: "ArchiveDocument",
                column: "DocId");

            migrationBuilder.CreateIndex(
                name: "IX_ArchiveDocument_DossierId_OrderNo",
                schema: "baoquan",
                table: "ArchiveDocument",
                columns: new[] { "DossierId", "OrderNo" });

            migrationBuilder.CreateIndex(
                name: "IX_ArchiveDocument_FondsId_Sha256",
                schema: "baoquan",
                table: "ArchiveDocument",
                columns: new[] { "FondsId", "Sha256" });

            migrationBuilder.CreateIndex(
                name: "IX_ArchiveDocumentData_DocumentId",
                schema: "baoquan",
                table: "ArchiveDocumentData",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_ArchiveDocumentData_FieldId_ShortValue",
                schema: "baoquan",
                table: "ArchiveDocumentData",
                columns: new[] { "FieldId", "ShortValue" });

            migrationBuilder.CreateIndex(
                name: "IX_ArchiveDossier",
                schema: "baoquan",
                table: "ArchiveDossier",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_ArchiveDossier_AccessionId",
                schema: "baoquan",
                table: "ArchiveDossier",
                column: "AccessionId");

            migrationBuilder.CreateIndex(
                name: "IX_ArchiveDossier_FileCode",
                schema: "baoquan",
                table: "ArchiveDossier",
                column: "FileCode");

            migrationBuilder.CreateIndex(
                name: "IX_ArchiveDossier_FondsId_GroupId",
                schema: "baoquan",
                table: "ArchiveDossier",
                columns: new[] { "FondsId", "GroupId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Accession",
                schema: "baoquan");

            migrationBuilder.DropTable(
                name: "AccessionPackage",
                schema: "baoquan");

            migrationBuilder.DropTable(
                name: "ArchiveDocument",
                schema: "baoquan");

            migrationBuilder.DropTable(
                name: "ArchiveDocumentData",
                schema: "baoquan");

            migrationBuilder.DropTable(
                name: "ArchiveDossier",
                schema: "baoquan");
        }
    }
}
