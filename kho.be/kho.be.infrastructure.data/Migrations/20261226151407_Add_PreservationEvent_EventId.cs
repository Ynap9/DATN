using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kho.be.infrastructure.data.Migrations
{
    /// <inheritdoc />
    public partial class Add_PreservationEvent_EventId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // NEWID() tính riêng cho từng dòng nên mỗi sự kiện cũ có một mã khác nhau
            migrationBuilder.AddColumn<Guid>(
                name: "EventId",
                schema: "baoquan",
                table: "PreservationEvent",
                type: "uniqueidentifier",
                nullable: false,
                defaultValueSql: "NEWID()");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EventId",
                schema: "baoquan",
                table: "PreservationEvent");
        }
    }
}
