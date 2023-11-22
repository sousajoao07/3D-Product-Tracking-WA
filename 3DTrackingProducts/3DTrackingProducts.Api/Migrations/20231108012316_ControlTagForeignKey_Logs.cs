using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class ControlTagForeignKeyLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Logs_Tags_TagEPC",
                table: "Logs");

            migrationBuilder.AlterColumn<string>(
                name: "TagEPC",
                table: "Logs",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AddColumn<string>(
                name: "ControlTagEPC",
                table: "Logs",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "5b4ebdb3-f7fb-4ed4-bf0e-b17cea44ad15", "AQAAAAIAAYagAAAAEKEqEo8ENIIVrcjtUIlmZivKosz7vA9Q4Vc/iKGTWR81D7nB5aF/wAehFdlqF+5csw==" });

            migrationBuilder.CreateIndex(
                name: "IX_Logs_ControlTagEPC",
                table: "Logs",
                column: "ControlTagEPC");

            migrationBuilder.AddForeignKey(
                name: "FK_Logs_ControlTags_ControlTagEPC",
                table: "Logs",
                column: "ControlTagEPC",
                principalTable: "ControlTags",
                principalColumn: "EPC");

            migrationBuilder.AddForeignKey(
                name: "FK_Logs_Tags_TagEPC",
                table: "Logs",
                column: "TagEPC",
                principalTable: "Tags",
                principalColumn: "EPC");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Logs_ControlTags_ControlTagEPC",
                table: "Logs");

            migrationBuilder.DropForeignKey(
                name: "FK_Logs_Tags_TagEPC",
                table: "Logs");

            migrationBuilder.DropIndex(
                name: "IX_Logs_ControlTagEPC",
                table: "Logs");

            migrationBuilder.DropColumn(
                name: "ControlTagEPC",
                table: "Logs");

            migrationBuilder.AlterColumn<string>(
                name: "TagEPC",
                table: "Logs",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "613feb3b-8ff5-40f4-9020-cfb15ef07c51", "AQAAAAIAAYagAAAAEFZGpeDKzU4GkKEQKwZiWn6UdpfuZ6yF5wLLudPb+XAJT0d/f8tI3VSBgn8mwNmV/Q==" });

            migrationBuilder.AddForeignKey(
                name: "FK_Logs_Tags_TagEPC",
                table: "Logs",
                column: "TagEPC",
                principalTable: "Tags",
                principalColumn: "EPC",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
