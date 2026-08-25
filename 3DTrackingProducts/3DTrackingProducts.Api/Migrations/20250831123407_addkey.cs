using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class addkey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_RackPositionsTags",
                table: "RackPositionsTags");

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "RackPositionsTags",
                type: "int",
                nullable: false,
                defaultValue: 0)
                .Annotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RackPositionsTags",
                table: "RackPositionsTags",
                column: "Id");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "c48e14db-0116-4c01-8755-d5d4f3a55f2f", "AQAAAAIAAYagAAAAEPi28uB6xzq6XlHHyA0Fx086jInSQkwN1YHXZ0815UQOhnU9uqZkfSGWjLVZh3x3jg==" });

            migrationBuilder.CreateIndex(
                name: "IX_RackPositionsTags_RackPositionId",
                table: "RackPositionsTags",
                column: "RackPositionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_RackPositionsTags",
                table: "RackPositionsTags");

            migrationBuilder.DropIndex(
                name: "IX_RackPositionsTags_RackPositionId",
                table: "RackPositionsTags");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "RackPositionsTags");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RackPositionsTags",
                table: "RackPositionsTags",
                columns: new[] { "RackPositionId", "TagEpc" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "6c3cea44-2b27-448a-8add-c76fcbf758fd", "AQAAAAIAAYagAAAAEJSm8wWvplSLCArQUi8P020ybWntAmh24f4Mr8L7HxdiJB2C6/dasRFESc4j9JzPTw==" });
        }
    }
}
