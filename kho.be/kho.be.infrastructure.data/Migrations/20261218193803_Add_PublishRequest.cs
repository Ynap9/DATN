using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_PublishRequest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "sudung");

            migrationBuilder.AddColumn<bool>(
                name: "IsPublic",
                schema: "baoquan",
                table: "Topic",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "NationalityScope",
                schema: "baoquan",
                table: "Topic",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationScope",
                schema: "baoquan",
                table: "Topic",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PublishLevel",
                schema: "baoquan",
                table: "ArchiveDossier",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "PublishNationalityScope",
                schema: "baoquan",
                table: "ArchiveDossier",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PublishOrganizationScope",
                schema: "baoquan",
                table: "ArchiveDossier",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PublishRequest",
                schema: "sudung",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ProposedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ProposedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DecidedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    DecidedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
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
                    table.PrimaryKey("PK_PublishRequest", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PublishRequestDossier",
                schema: "sudung",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequestId = table.Column<int>(type: "int", nullable: false),
                    DossierId = table.Column<int>(type: "int", nullable: false),
                    OldLevel = table.Column<int>(type: "int", nullable: false),
                    NewLevel = table.Column<int>(type: "int", nullable: false),
                    OldNationalityScope = table.Column<int>(type: "int", nullable: true),
                    NewNationalityScope = table.Column<int>(type: "int", nullable: true),
                    OldOrganizationScope = table.Column<int>(type: "int", nullable: true),
                    NewOrganizationScope = table.Column<int>(type: "int", nullable: true),
                    Applied = table.Column<bool>(type: "bit", nullable: false),
                    SkipReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PublishRequestDossier", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PublishRequest",
                schema: "sudung",
                table: "PublishRequest",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_PublishRequest_Code",
                schema: "sudung",
                table: "PublishRequest",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PublishRequest_Status",
                schema: "sudung",
                table: "PublishRequest",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_PublishRequestDossier_DossierId",
                schema: "sudung",
                table: "PublishRequestDossier",
                column: "DossierId");

            migrationBuilder.CreateIndex(
                name: "IX_PublishRequestDossier_RequestId_DossierId",
                schema: "sudung",
                table: "PublishRequestDossier",
                columns: new[] { "RequestId", "DossierId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PublishRequest",
                schema: "sudung");

            migrationBuilder.DropTable(
                name: "PublishRequestDossier",
                schema: "sudung");

            migrationBuilder.DropColumn(
                name: "IsPublic",
                schema: "baoquan",
                table: "Topic");

            migrationBuilder.DropColumn(
                name: "NationalityScope",
                schema: "baoquan",
                table: "Topic");

            migrationBuilder.DropColumn(
                name: "OrganizationScope",
                schema: "baoquan",
                table: "Topic");

            migrationBuilder.DropColumn(
                name: "PublishLevel",
                schema: "baoquan",
                table: "ArchiveDossier");

            migrationBuilder.DropColumn(
                name: "PublishNationalityScope",
                schema: "baoquan",
                table: "ArchiveDossier");

            migrationBuilder.DropColumn(
                name: "PublishOrganizationScope",
                schema: "baoquan",
                table: "ArchiveDossier");
        }
    }
}
