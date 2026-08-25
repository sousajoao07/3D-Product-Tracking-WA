using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class DistanceOnRackPositionTag : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<float>(
                name: "Distance",
                table: "RackPositionsTags",
                type: "real",
                nullable: false,
                defaultValue: 0f);

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "6c3cea44-2b27-448a-8add-c76fcbf758fd", "AQAAAAIAAYagAAAAEJSm8wWvplSLCArQUi8P020ybWntAmh24f4Mr8L7HxdiJB2C6/dasRFESc4j9JzPTw==" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Distance",
                table: "RackPositionsTags");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "8ff552b4-0141-484d-a07d-7a9ee6095909", "AQAAAAIAAYagAAAAEFyoATZqeKgf4kf2TPGYAmxt5pACOmqG+VAYLXWIIZLqF11xaPG+gRHyYvPa8MOgcg==" });
        }
    }
}
