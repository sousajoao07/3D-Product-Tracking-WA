using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddRoomCalibration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RoomCalibrations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AppliedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoomCalibrations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RoomCalibrations_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RoomCalibrationPoints",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoomCalibrationId = table.Column<int>(type: "int", nullable: false),
                    Distance = table.Column<double>(type: "float", nullable: false),
                    Rssi = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoomCalibrationPoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RoomCalibrationPoints_RoomCalibrations_RoomCalibrationId",
                        column: x => x.RoomCalibrationId,
                        principalTable: "RoomCalibrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "bdffa515-d01f-4354-a01e-5d940a52eb68", "AQAAAAIAAYagAAAAEAp3x5INUgOTGydJy+8KDK1nAnJJTtDFDeKQOVDxmRkHZCE5XCh1UXRekntEMH+pbg==" });

            migrationBuilder.CreateIndex(
                name: "IX_RoomCalibrationPoints_RoomCalibrationId",
                table: "RoomCalibrationPoints",
                column: "RoomCalibrationId");

            migrationBuilder.CreateIndex(
                name: "IX_RoomCalibrations_RoomId",
                table: "RoomCalibrations",
                column: "RoomId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RoomCalibrationPoints");

            migrationBuilder.DropTable(
                name: "RoomCalibrations");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "03ba9c24-5481-406d-bf1d-0cb6a4e83029", "AQAAAAIAAYagAAAAEHc75Tb+nGCJG67PlxZ5C/fZDU+OeBzMffkkQN6vXn5pIlVZRElWyqW63Dra0zHDgQ==" });
        }
    }
}
