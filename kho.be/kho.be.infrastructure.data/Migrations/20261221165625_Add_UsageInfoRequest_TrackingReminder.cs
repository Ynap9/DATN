using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_UsageInfoRequest_TrackingReminder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CatalogFields",
                schema: "sudung",
                table: "UsageRequest",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InfoDescription",
                schema: "sudung",
                table: "UsageRequest",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "InfoForm",
                schema: "sudung",
                table: "UsageRequest",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InfoTopic",
                schema: "sudung",
                table: "UsageRequest",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResultApprovedBy",
                schema: "sudung",
                table: "UsageRequest",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResultApprovedDate",
                schema: "sudung",
                table: "UsageRequest",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResultExtraObjectKeys",
                schema: "sudung",
                table: "UsageRequest",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResultFileName",
                schema: "sudung",
                table: "UsageRequest",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResultNote",
                schema: "sudung",
                table: "UsageRequest",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResultObjectKey",
                schema: "sudung",
                table: "UsageRequest",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResultSignedObjectKey",
                schema: "sudung",
                table: "UsageRequest",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResultSigningBatchId",
                schema: "sudung",
                table: "UsageRequest",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "RequestItemId",
                schema: "sudung",
                table: "UsageCopy",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "DossierId",
                schema: "sudung",
                table: "UsageCopy",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateTable(
                name: "TrackingReminder",
                schema: "sudung",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RefType = table.Column<int>(type: "int", nullable: false),
                    RefId = table.Column<int>(type: "int", nullable: false),
                    Milestone = table.Column<int>(type: "int", nullable: false),
                    SentDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrackingReminder", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TrackingReminder_RefType_RefId_Milestone",
                schema: "sudung",
                table: "TrackingReminder",
                columns: new[] { "RefType", "RefId", "Milestone" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TrackingReminder",
                schema: "sudung");

            migrationBuilder.DropColumn(
                name: "CatalogFields",
                schema: "sudung",
                table: "UsageRequest");

            migrationBuilder.DropColumn(
                name: "InfoDescription",
                schema: "sudung",
                table: "UsageRequest");

            migrationBuilder.DropColumn(
                name: "InfoForm",
                schema: "sudung",
                table: "UsageRequest");

            migrationBuilder.DropColumn(
                name: "InfoTopic",
                schema: "sudung",
                table: "UsageRequest");

            migrationBuilder.DropColumn(
                name: "ResultApprovedBy",
                schema: "sudung",
                table: "UsageRequest");

            migrationBuilder.DropColumn(
                name: "ResultApprovedDate",
                schema: "sudung",
                table: "UsageRequest");

            migrationBuilder.DropColumn(
                name: "ResultExtraObjectKeys",
                schema: "sudung",
                table: "UsageRequest");

            migrationBuilder.DropColumn(
                name: "ResultFileName",
                schema: "sudung",
                table: "UsageRequest");

            migrationBuilder.DropColumn(
                name: "ResultNote",
                schema: "sudung",
                table: "UsageRequest");

            migrationBuilder.DropColumn(
                name: "ResultObjectKey",
                schema: "sudung",
                table: "UsageRequest");

            migrationBuilder.DropColumn(
                name: "ResultSignedObjectKey",
                schema: "sudung",
                table: "UsageRequest");

            migrationBuilder.DropColumn(
                name: "ResultSigningBatchId",
                schema: "sudung",
                table: "UsageRequest");

            migrationBuilder.AlterColumn<int>(
                name: "RequestItemId",
                schema: "sudung",
                table: "UsageCopy",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "DossierId",
                schema: "sudung",
                table: "UsageCopy",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
