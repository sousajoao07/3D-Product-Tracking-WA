using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class add : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "40673d56-42f8-4f00-b6e8-da410fc564c5", "AQAAAAIAAYagAAAAEPg4ZEuylEz1M+DBDB725FDradk6THS7xcA8w/bKKsWfOZi2tiQi47TxfggFhd/Zzw==" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "d0def4ca-8e5d-4b35-9c83-85f3cbd41ab4", "AQAAAAIAAYagAAAAEGxAb47pASKiJbTB0yDTZpINaEz2CBpx9iBelnT4dOfgeGkqmEDkixojXjUJcZDgZA==" });
        }
    }
}
