using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class LogTimestampIndex : Migration
    {
        // The AspNetUsers seed re-hashes the admin password with a fresh salt on every model build,
        // so EF scaffolds an UpdateData for it into whatever migration comes next. It is unrelated
        // to this change and has been removed.

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Logs_Timestamp",
                table: "Logs",
                column: "Timestamp");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Logs_Timestamp",
                table: "Logs");
        }
    }
}
