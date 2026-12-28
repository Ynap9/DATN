using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_SearchOutbox_DocumentPageText_SearchKeywordLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DocumentPageText",
                schema: "baoquan",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    PageNumber = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Source = table.Column<int>(type: "int", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentPageText", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SearchKeywordLog",
                schema: "sudung",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Keyword = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    KeywordNormalized = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Audience = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    SearchTab = table.Column<int>(type: "int", nullable: false),
                    ResultCount = table.Column<int>(type: "int", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SearchKeywordLog", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SearchOutbox",
                schema: "baoquan",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DossierId = table.Column<int>(type: "int", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    NextAttemptDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastError = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SearchOutbox", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentPageText_DocumentId_PageNumber",
                schema: "baoquan",
                table: "DocumentPageText",
                columns: new[] { "DocumentId", "PageNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SearchKeywordLog_Audience_KeywordNormalized",
                schema: "sudung",
                table: "SearchKeywordLog",
                columns: new[] { "Audience", "KeywordNormalized" });

            migrationBuilder.CreateIndex(
                name: "IX_SearchKeywordLog_CreatedDate",
                schema: "sudung",
                table: "SearchKeywordLog",
                column: "CreatedDate");

            migrationBuilder.CreateIndex(
                name: "IX_SearchKeywordLog_UserId_CreatedDate",
                schema: "sudung",
                table: "SearchKeywordLog",
                columns: new[] { "UserId", "CreatedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SearchOutbox_NextAttemptDate",
                schema: "baoquan",
                table: "SearchOutbox",
                column: "NextAttemptDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocumentPageText",
                schema: "baoquan");

            migrationBuilder.DropTable(
                name: "SearchKeywordLog",
                schema: "sudung");

            migrationBuilder.DropTable(
                name: "SearchOutbox",
                schema: "baoquan");
        }
    }
}
