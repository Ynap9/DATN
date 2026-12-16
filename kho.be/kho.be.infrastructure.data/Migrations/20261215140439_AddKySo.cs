using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class AddKySo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "kyso");

            migrationBuilder.CreateTable(
                name: "SigningBatch",
                schema: "kyso",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    CertificateThumbprint = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CertificateSerialNumber = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CertificateSubject = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CertificateIssuer = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    TotalFiles = table.Column<int>(type: "int", nullable: false),
                    SignedFiles = table.Column<int>(type: "int", nullable: false),
                    FailedFiles = table.Column<int>(type: "int", nullable: false),
                    StopReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SignedFolderName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_SigningBatch", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SigningBatchFile",
                schema: "kyso",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SigningBatchId = table.Column<int>(type: "int", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SourceObjectKey = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    SignedObjectKey = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SourceSha256 = table.Column<string>(type: "char(64)", maxLength: 64, nullable: true),
                    SignedSha256 = table.Column<string>(type: "char(64)", maxLength: 64, nullable: true),
                    OcspProducedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PadesLevel = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ErrorMessage = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SignedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TimestampedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsSignatureValid = table.Column<bool>(type: "bit", nullable: true),
                    SignatureValidationMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_SigningBatchFile", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Template",
                schema: "kyso",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    SigningReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SigningLocation = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StampImageObjectKey = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    WetSignatureImageObjectKey = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsShowDigitalSignature = table.Column<bool>(type: "bit", nullable: false),
                    IsDigitalSignatureInImage = table.Column<bool>(type: "bit", nullable: false),
                    AllowSigningSignedPdf = table.Column<bool>(type: "bit", nullable: false),
                    StampIntensity = table.Column<int>(type: "int", nullable: false),
                    WetSignatureIntensity = table.Column<int>(type: "int", nullable: false),
                    WetSignatureStrokeWidth = table.Column<int>(type: "int", nullable: false),
                    DigitalSignatureColor = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    DigitalSignatureFont = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DigitalSignatureFontSize = table.Column<double>(type: "float", nullable: false),
                    WetSignatureColor = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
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
                    table.PrimaryKey("PK_Template", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TemplatePosition",
                schema: "kyso",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    PageNumber = table.Column<int>(type: "int", nullable: false),
                    XRatio = table.Column<double>(type: "float", nullable: false),
                    YRatio = table.Column<double>(type: "float", nullable: false),
                    WidthRatio = table.Column<double>(type: "float", nullable: false),
                    HeightRatio = table.Column<double>(type: "float", nullable: false),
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
                    table.PrimaryKey("PK_TemplatePosition", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SigningBatch",
                schema: "kyso",
                table: "SigningBatch",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_SigningBatchFile",
                schema: "kyso",
                table: "SigningBatchFile",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_SigningBatchFile_SigningBatchId_Status_Order",
                schema: "kyso",
                table: "SigningBatchFile",
                columns: new[] { "SigningBatchId", "Status", "Order" });

            migrationBuilder.CreateIndex(
                name: "IX_Template",
                schema: "kyso",
                table: "Template",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_TemplatePosition",
                schema: "kyso",
                table: "TemplatePosition",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_TemplatePosition_TemplateId",
                schema: "kyso",
                table: "TemplatePosition",
                column: "TemplateId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SigningBatch",
                schema: "kyso");

            migrationBuilder.DropTable(
                name: "SigningBatchFile",
                schema: "kyso");

            migrationBuilder.DropTable(
                name: "Template",
                schema: "kyso");

            migrationBuilder.DropTable(
                name: "TemplatePosition",
                schema: "kyso");
        }
    }
}
