using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sh.be.infrastructure.data.Migrations.Construction
{
    /// <inheritdoc />
    public partial class Limit_SubmissionData_Data_Add_Log_UserId_Index : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Data",
                schema: "construction",
                table: "SubmissionData",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionQaLog_UserId_CreatedDate",
                schema: "construction",
                table: "SubmissionQaLog",
                columns: new[] { "UserId", "CreatedDate" },
                filter: "[Deleted] = 0")
                .Annotation("SqlServer:Include", new[] { "SubmissionId" });

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionLog_UserId_CreatedDate",
                schema: "construction",
                table: "SubmissionLog",
                columns: new[] { "UserId", "CreatedDate" },
                filter: "[Deleted] = 0")
                .Annotation("SqlServer:Include", new[] { "SubmissionId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SubmissionQaLog_UserId_CreatedDate",
                schema: "construction",
                table: "SubmissionQaLog");

            migrationBuilder.DropIndex(
                name: "IX_SubmissionLog_UserId_CreatedDate",
                schema: "construction",
                table: "SubmissionLog");

            migrationBuilder.AlterColumn<string>(
                name: "Data",
                schema: "construction",
                table: "SubmissionData",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000);
        }
    }
}
