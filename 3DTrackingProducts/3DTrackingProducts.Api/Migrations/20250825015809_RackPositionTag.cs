using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class RackPositionTag : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RackPositionsTags",
                columns: table => new
                {
                    RackPositionId = table.Column<int>(type: "int", nullable: false),
                    TagEpc = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RackPositionsTags", x => new { x.RackPositionId, x.TagEpc });
                    table.ForeignKey(
                        name: "FK_RackPositionsTags_RackPositions_RackPositionId",
                        column: x => x.RackPositionId,
                        principalTable: "RackPositions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RackPositionsTags_Tags_TagEpc",
                        column: x => x.TagEpc,
                        principalTable: "Tags",
                        principalColumn: "EPC",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "8ff552b4-0141-484d-a07d-7a9ee6095909", "AQAAAAIAAYagAAAAEFyoATZqeKgf4kf2TPGYAmxt5pACOmqG+VAYLXWIIZLqF11xaPG+gRHyYvPa8MOgcg==" });

            migrationBuilder.CreateIndex(
                name: "IX_RackPositionsTags_TagEpc",
                table: "RackPositionsTags",
                column: "TagEpc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RackPositionsTags");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "a3f7bc1c-35b0-4303-b276-fda7b9059ef5", "AQAAAAIAAYagAAAAEF6lMIGfqCK762N+UN05SkGhsGeTD45r4eN9XILoyVuBvL+7fEGq/cFFAoMXVWoNUg==" });
        }
    }
}
