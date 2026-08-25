using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class addDeleteCascadingOnTagTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Logs_Tags_TagEPC",
                table: "Logs");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "180c5ab3-50cf-4351-80f2-dba447a36f52", "AQAAAAIAAYagAAAAEN9LjEU95FrC0uamYR6VnmneTM1EAgtOXwdgI2o5YJkMT19CEb6i3JmJwVjplH2HOg==" });

            migrationBuilder.AddForeignKey(
                name: "FK_Logs_Tags_TagEPC",
                table: "Logs",
                column: "TagEPC",
                principalTable: "Tags",
                principalColumn: "EPC",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Logs_Tags_TagEPC",
                table: "Logs");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "40673d56-42f8-4f00-b6e8-da410fc564c5", "AQAAAAIAAYagAAAAEPg4ZEuylEz1M+DBDB725FDradk6THS7xcA8w/bKKsWfOZi2tiQi47TxfggFhd/Zzw==" });

            migrationBuilder.AddForeignKey(
                name: "FK_Logs_Tags_TagEPC",
                table: "Logs",
                column: "TagEPC",
                principalTable: "Tags",
                principalColumn: "EPC");
        }
    }
}
