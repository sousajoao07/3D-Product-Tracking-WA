using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class RemoveTagGroup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tags_TagsGroups_TagGroupId",
                table: "Tags");

            migrationBuilder.DropTable(
                name: "TagsGroups");

            migrationBuilder.DropIndex(
                name: "IX_Tags_TagGroupId",
                table: "Tags");

            migrationBuilder.DropColumn(
                name: "TagGroupId",
                table: "Tags");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "a3f7bc1c-35b0-4303-b276-fda7b9059ef5", "AQAAAAIAAYagAAAAEF6lMIGfqCK762N+UN05SkGhsGeTD45r4eN9XILoyVuBvL+7fEGq/cFFAoMXVWoNUg==" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TagGroupId",
                table: "Tags",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TagsGroups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PositionId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TagsGroups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TagsGroups_RackPositions_PositionId",
                        column: x => x.PositionId,
                        principalTable: "RackPositions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "27d57c69-8ee8-4d91-b76c-69cd552aab40", "AQAAAAIAAYagAAAAEF55c1yW2H5vl+seiDS86Y0c5VzB8/GPJ1vt3DKgdy9SuFsSPEbh7AlO6DFIW6nYYw==" });

            migrationBuilder.CreateIndex(
                name: "IX_Tags_TagGroupId",
                table: "Tags",
                column: "TagGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_TagsGroups_PositionId",
                table: "TagsGroups",
                column: "PositionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Tags_TagsGroups_TagGroupId",
                table: "Tags",
                column: "TagGroupId",
                principalTable: "TagsGroups",
                principalColumn: "Id");
        }
    }
}
