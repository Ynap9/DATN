using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sh.be.infrastructure.data.Migrations.DigitalSignature
{
    /// <inheritdoc />
    public partial class Add_Signing_Evidence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Kind",
                schema: "digitalsignature",
                table: "Template",
                type: "int",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<DateTime>(
                name: "OcspProducedAt",
                schema: "digitalsignature",
                table: "SigningBatchFile",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PadesLevel",
                schema: "digitalsignature",
                table: "SigningBatchFile",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SignedSha256",
                schema: "digitalsignature",
                table: "SigningBatchFile",
                type: "char(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceSha256",
                schema: "digitalsignature",
                table: "SigningBatchFile",
                type: "char(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CertificateIssuer",
                schema: "digitalsignature",
                table: "SigningBatch",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CertificateSerialNumber",
                schema: "digitalsignature",
                table: "SigningBatch",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CertificateSubject",
                schema: "digitalsignature",
                table: "SigningBatch",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kind",
                schema: "digitalsignature",
                table: "Template");

            migrationBuilder.DropColumn(
                name: "OcspProducedAt",
                schema: "digitalsignature",
                table: "SigningBatchFile");

            migrationBuilder.DropColumn(
                name: "PadesLevel",
                schema: "digitalsignature",
                table: "SigningBatchFile");

            migrationBuilder.DropColumn(
                name: "SignedSha256",
                schema: "digitalsignature",
                table: "SigningBatchFile");

            migrationBuilder.DropColumn(
                name: "SourceSha256",
                schema: "digitalsignature",
                table: "SigningBatchFile");

            migrationBuilder.DropColumn(
                name: "CertificateIssuer",
                schema: "digitalsignature",
                table: "SigningBatch");

            migrationBuilder.DropColumn(
                name: "CertificateSerialNumber",
                schema: "digitalsignature",
                table: "SigningBatch");

            migrationBuilder.DropColumn(
                name: "CertificateSubject",
                schema: "digitalsignature",
                table: "SigningBatch");
        }
    }
}
