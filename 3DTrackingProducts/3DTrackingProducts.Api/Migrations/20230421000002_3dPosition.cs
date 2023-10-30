using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class _3dPosition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "613feb3b-8ff5-40f4-9020-cfb15ef07c51", "AQAAAAIAAYagAAAAEFZGpeDKzU4GkKEQKwZiWn6UdpfuZ6yF5wLLudPb+XAJT0d/f8tI3VSBgn8mwNmV/Q==" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "4a2b93a6-d044-43ba-ba1f-b740ae4b0a2f", "AQAAAAIAAYagAAAAECUyQJ1OZZS6mS1e8TU8qELpheH7TJNmSj+8H5aGa4R5jRP+gpqQHhW4nI8k8v0Ajg==" });
        }
    }
}
