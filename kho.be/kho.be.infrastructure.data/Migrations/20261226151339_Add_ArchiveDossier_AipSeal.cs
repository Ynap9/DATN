using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_ArchiveDossier_AipSeal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AipSealedDate",
                schema: "baoquan",
                table: "ArchiveDossier",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AipSha256",
                schema: "baoquan",
                table: "ArchiveDossier",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AipSealedDate",
                schema: "baoquan",
                table: "ArchiveDossier");

            migrationBuilder.DropColumn(
                name: "AipSha256",
                schema: "baoquan",
                table: "ArchiveDossier");
        }
    }
}
