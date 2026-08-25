using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class RoomsTags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RoomsTags",
                columns: table => new
                {
                    RoomID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TagID = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoomsTags", x => new { x.RoomID, x.TagID });
                    table.ForeignKey(
                        name: "FK_RoomsTags_Rooms_RoomID",
                        column: x => x.RoomID,
                        principalTable: "Rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RoomsTags_Tags_TagID",
                        column: x => x.TagID,
                        principalTable: "Tags",
                        principalColumn: "EPC",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "fa822732-f9c2-481d-ab91-7c5117e1ba2c", "AQAAAAIAAYagAAAAEFJXDcc5e5LFFqM+klyJwrSV0NAvyzjIGI7r1RrkVzl+6cxDz8hiLKc3lKRYAm/9ag==" });

            migrationBuilder.CreateIndex(
                name: "IX_RoomsTags_TagID",
                table: "RoomsTags",
                column: "TagID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RoomsTags");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "5b4ebdb3-f7fb-4ed4-bf0e-b17cea44ad15", "AQAAAAIAAYagAAAAEKEqEo8ENIIVrcjtUIlmZivKosz7vA9Q4Vc/iKGTWR81D7nB5aF/wAehFdlqF+5csw==" });
        }
    }
}
