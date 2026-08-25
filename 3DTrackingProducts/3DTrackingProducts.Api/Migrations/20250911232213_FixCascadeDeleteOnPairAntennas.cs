using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class FixCascadeDeleteOnPairAntennas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ControlTags_Rooms_RoomId",
                table: "ControlTags");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "a263cb8e-6087-4343-b4c2-0e408924a261", "AQAAAAIAAYagAAAAENlGqyiB/xnWy8q2E/rPk4ggNrykjzltFQ0tX9bTgDSIaZEQo5x8IY81nZS61G5QoA==" });

            migrationBuilder.AddForeignKey(
                name: "FK_ControlTags_Rooms_RoomId",
                table: "ControlTags",
                column: "RoomId",
                principalTable: "Rooms",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ControlTags_Rooms_RoomId",
                table: "ControlTags");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "180c5ab3-50cf-4351-80f2-dba447a36f52", "AQAAAAIAAYagAAAAEN9LjEU95FrC0uamYR6VnmneTM1EAgtOXwdgI2o5YJkMT19CEb6i3JmJwVjplH2HOg==" });

            migrationBuilder.AddForeignKey(
                name: "FK_ControlTags_Rooms_RoomId",
                table: "ControlTags",
                column: "RoomId",
                principalTable: "Rooms",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
