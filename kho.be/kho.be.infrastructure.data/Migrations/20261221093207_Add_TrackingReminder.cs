using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_TrackingReminder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
        }
    }
}
