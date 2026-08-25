using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class CascadeOnRoomTagTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RoomsTags_Rooms_RoomID",
                table: "RoomsTags");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "a785b0b8-26c9-4eee-93b0-53f32376511d", "AQAAAAIAAYagAAAAEPRnbRgva4Jaf63InL/hJ25j7lkigrLSCjBV/WvmKWkLIqCiV/cGox6XPb+2bK8z0g==" });

            migrationBuilder.AddForeignKey(
                name: "FK_RoomsTags_Rooms_RoomID",
                table: "RoomsTags",
                column: "RoomID",
                principalTable: "Rooms",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RoomsTags_Rooms_RoomID",
                table: "RoomsTags");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "a263cb8e-6087-4343-b4c2-0e408924a261", "AQAAAAIAAYagAAAAENlGqyiB/xnWy8q2E/rPk4ggNrykjzltFQ0tX9bTgDSIaZEQo5x8IY81nZS61G5QoA==" });

            migrationBuilder.AddForeignKey(
                name: "FK_RoomsTags_Rooms_RoomID",
                table: "RoomsTags",
                column: "RoomID",
                principalTable: "Rooms",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
