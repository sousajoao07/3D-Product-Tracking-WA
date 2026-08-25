using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class Racks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PairAntennas_Rooms_idRoom",
                table: "PairAntennas");

            migrationBuilder.DropForeignKey(
                name: "FK_RoomsTags_Rooms_RoomID",
                table: "RoomsTags");

            migrationBuilder.AddColumn<int>(
                name: "TagGroupId",
                table: "Tags",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Racks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Lines = table.Column<int>(type: "int", nullable: false),
                    Columns = table.Column<int>(type: "int", nullable: false),
                    PositionX = table.Column<double>(type: "float", nullable: false),
                    PositionY = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Racks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Racks_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RackPositions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Line = table.Column<int>(type: "int", nullable: false),
                    Column = table.Column<int>(type: "int", nullable: false),
                    RackId = table.Column<int>(type: "int", nullable: false),
                    EPC = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RackPositions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RackPositions_ControlTags_EPC",
                        column: x => x.EPC,
                        principalTable: "ControlTags",
                        principalColumn: "EPC",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RackPositions_Racks_RackId",
                        column: x => x.RackId,
                        principalTable: "Racks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TagsGroups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PositionId = table.Column<int>(type: "int", nullable: false)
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
                name: "IX_RackPositions_EPC",
                table: "RackPositions",
                column: "EPC",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RackPositions_RackId",
                table: "RackPositions",
                column: "RackId");

            migrationBuilder.CreateIndex(
                name: "IX_Racks_RoomId",
                table: "Racks",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "IX_TagsGroups_PositionId",
                table: "TagsGroups",
                column: "PositionId");

            migrationBuilder.AddForeignKey(
                name: "FK_PairAntennas_Rooms_idRoom",
                table: "PairAntennas",
                column: "idRoom",
                principalTable: "Rooms",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RoomsTags_Rooms_RoomID",
                table: "RoomsTags",
                column: "RoomID",
                principalTable: "Rooms",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Tags_TagsGroups_TagGroupId",
                table: "Tags",
                column: "TagGroupId",
                principalTable: "TagsGroups",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PairAntennas_Rooms_idRoom",
                table: "PairAntennas");

            migrationBuilder.DropForeignKey(
                name: "FK_RoomsTags_Rooms_RoomID",
                table: "RoomsTags");

            migrationBuilder.DropForeignKey(
                name: "FK_Tags_TagsGroups_TagGroupId",
                table: "Tags");

            migrationBuilder.DropTable(
                name: "TagsGroups");

            migrationBuilder.DropTable(
                name: "RackPositions");

            migrationBuilder.DropTable(
                name: "Racks");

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
                values: new object[] { "d0193990-b109-4162-b0de-df342415d9d6", "AQAAAAIAAYagAAAAEIynipTWZa0CfWUNqbMoST2HCbG3eOSu6Ej9GiHhLrZaGSeTogCc3VOz/yrV//WpcA==" });

            migrationBuilder.AddForeignKey(
                name: "FK_PairAntennas_Rooms_idRoom",
                table: "PairAntennas",
                column: "idRoom",
                principalTable: "Rooms",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RoomsTags_Rooms_RoomID",
                table: "RoomsTags",
                column: "RoomID",
                principalTable: "Rooms",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
