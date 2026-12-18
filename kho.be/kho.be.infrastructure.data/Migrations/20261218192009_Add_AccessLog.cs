using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_AccessLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "sudung");

            migrationBuilder.CreateTable(
                name: "AccessLog",
                schema: "sudung",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Action = table.Column<int>(type: "int", nullable: false),
                    DossierId = table.Column<int>(type: "int", nullable: false),
                    DocumentId = table.Column<int>(type: "int", nullable: true),
                    FileCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DocId = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccessLog", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccessLog_CreatedDate",
                schema: "sudung",
                table: "AccessLog",
                column: "CreatedDate");

            migrationBuilder.CreateIndex(
                name: "IX_AccessLog_DossierId",
                schema: "sudung",
                table: "AccessLog",
                column: "DossierId");

            migrationBuilder.CreateIndex(
                name: "IX_AccessLog_UserId",
                schema: "sudung",
                table: "AccessLog",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccessLog",
                schema: "sudung");
        }
    }
}
