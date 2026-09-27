using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class KeepRoomCalibrationHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RoomCalibrations_RoomId",
                table: "RoomCalibrations");

            migrationBuilder.AddColumn<DateTime>(
                name: "DeactivatedAt",
                table: "RoomCalibrations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "RoomCalibrations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "619dff3e-0e16-4a9f-8b67-ffcff93e98e6", "AQAAAAIAAYagAAAAENT4PPB4gGDDYASw4XCOTFX3vXFquVaa7hEUBhenpUZ9SrY9XBgBZWXkWgdGrZjbAQ==" });

            migrationBuilder.CreateIndex(
                name: "IX_RoomCalibrations_RoomId",
                table: "RoomCalibrations",
                column: "RoomId",
                unique: true,
                filter: "[DeactivatedAt] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RoomCalibrations_RoomId",
                table: "RoomCalibrations");

            migrationBuilder.DropColumn(
                name: "DeactivatedAt",
                table: "RoomCalibrations");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "RoomCalibrations");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "bdffa515-d01f-4354-a01e-5d940a52eb68", "AQAAAAIAAYagAAAAEAp3x5INUgOTGydJy+8KDK1nAnJJTtDFDeKQOVDxmRkHZCE5XCh1UXRekntEMH+pbg==" });

            migrationBuilder.CreateIndex(
                name: "IX_RoomCalibrations_RoomId",
                table: "RoomCalibrations",
                column: "RoomId",
                unique: true);
        }
    }
}
