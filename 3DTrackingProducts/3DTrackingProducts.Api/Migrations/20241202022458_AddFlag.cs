using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddFlag : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "WithZ0",
                table: "Tag3DPositions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "d0193990-b109-4162-b0de-df342415d9d6", "AQAAAAIAAYagAAAAEIynipTWZa0CfWUNqbMoST2HCbG3eOSu6Ej9GiHhLrZaGSeTogCc3VOz/yrV//WpcA==" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WithZ0",
                table: "Tag3DPositions");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "e6267756-e7f7-4551-8ede-a6fdeaab9132", "AQAAAAIAAYagAAAAEDkcGHt9QmZmQ+hly+6EsJ3pjxM3MB7O0NVfK6P50aOKnohIo6GchEZumVx6C+WDNw==" });
        }
    }
}
