using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class heightdiff : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "DistanceDifference",
                table: "Tag3DPositions",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "e6267756-e7f7-4551-8ede-a6fdeaab9132", "AQAAAAIAAYagAAAAEDkcGHt9QmZmQ+hly+6EsJ3pjxM3MB7O0NVfK6P50aOKnohIo6GchEZumVx6C+WDNw==" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DistanceDifference",
                table: "Tag3DPositions");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "fa822732-f9c2-481d-ab91-7c5117e1ba2c", "AQAAAAIAAYagAAAAEFJXDcc5e5LFFqM+klyJwrSV0NAvyzjIGI7r1RrkVzl+6cxDz8hiLKc3lKRYAm/9ag==" });
        }
    }
}
