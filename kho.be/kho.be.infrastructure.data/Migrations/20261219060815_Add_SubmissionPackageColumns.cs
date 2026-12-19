using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_SubmissionPackageColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AccessionPackageId",
                schema: "baoquan",
                table: "ArchiveDossier",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Kind",
                schema: "baoquan",
                table: "ArchiveDossier",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                schema: "baoquan",
                table: "ArchiveDossier",
                type: "nvarchar(1)",
                maxLength: 1,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BackgroundTaskId",
                schema: "baoquan",
                table: "AccessionPackage",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DocumentCount",
                schema: "baoquan",
                table: "AccessionPackage",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "DossierCount",
                schema: "baoquan",
                table: "AccessionPackage",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ErrorsJson",
                schema: "baoquan",
                table: "AccessionPackage",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FromNo",
                schema: "baoquan",
                table: "AccessionPackage",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ToNo",
                schema: "baoquan",
                table: "AccessionPackage",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WarningsJson",
                schema: "baoquan",
                table: "AccessionPackage",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RegistrationId",
                schema: "baoquan",
                table: "Accession",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SubmissionAttachment",
                schema: "thunop",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegistrationId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Size = table.Column<long>(type: "bigint", nullable: false),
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
                    table.PrimaryKey("PK_SubmissionAttachment", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ArchiveDossier_AccessionPackageId",
                schema: "baoquan",
                table: "ArchiveDossier",
                column: "AccessionPackageId");

            migrationBuilder.CreateIndex(
                name: "IX_Accession_RegistrationId",
                schema: "baoquan",
                table: "Accession",
                column: "RegistrationId");

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionAttachment_RegistrationId",
                schema: "thunop",
                table: "SubmissionAttachment",
                column: "RegistrationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SubmissionAttachment",
                schema: "thunop");

            migrationBuilder.DropIndex(
                name: "IX_ArchiveDossier_AccessionPackageId",
                schema: "baoquan",
                table: "ArchiveDossier");

            migrationBuilder.DropIndex(
                name: "IX_Accession_RegistrationId",
                schema: "baoquan",
                table: "Accession");

            migrationBuilder.DropColumn(
                name: "AccessionPackageId",
                schema: "baoquan",
                table: "ArchiveDossier");

            migrationBuilder.DropColumn(
                name: "Kind",
                schema: "baoquan",
                table: "ArchiveDossier");

            migrationBuilder.DropColumn(
                name: "Source",
                schema: "baoquan",
                table: "ArchiveDossier");

            migrationBuilder.DropColumn(
                name: "BackgroundTaskId",
                schema: "baoquan",
                table: "AccessionPackage");

            migrationBuilder.DropColumn(
                name: "DocumentCount",
                schema: "baoquan",
                table: "AccessionPackage");

            migrationBuilder.DropColumn(
                name: "DossierCount",
                schema: "baoquan",
                table: "AccessionPackage");

            migrationBuilder.DropColumn(
                name: "ErrorsJson",
                schema: "baoquan",
                table: "AccessionPackage");

            migrationBuilder.DropColumn(
                name: "FromNo",
                schema: "baoquan",
                table: "AccessionPackage");

            migrationBuilder.DropColumn(
                name: "ToNo",
                schema: "baoquan",
                table: "AccessionPackage");

            migrationBuilder.DropColumn(
                name: "WarningsJson",
                schema: "baoquan",
                table: "AccessionPackage");

            migrationBuilder.DropColumn(
                name: "RegistrationId",
                schema: "baoquan",
                table: "Accession");
        }
    }
}
