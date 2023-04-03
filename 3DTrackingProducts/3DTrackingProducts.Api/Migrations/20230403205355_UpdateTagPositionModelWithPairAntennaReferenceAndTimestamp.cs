using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class UpdateTagPositionModelWithPairAntennaReferenceAndTimestamp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "DateTime",
                table: "TagPositions",
                newName: "Timestamp");

            migrationBuilder.AddColumn<Guid>(
                name: "PairAntennaId",
                table: "TagPositions",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: new Guid("15c86f2f-7c05-4590-b7bb-1337c0055db9"),
                column: "ConcurrencyStamp",
                value: null);

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: new Guid("d4e1506b-76f9-4774-b6d1-3a57ddb47f32"),
                column: "ConcurrencyStamp",
                value: null);

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "4b2b5a97-8755-4cc9-af0f-bdf63fbb8ff7", "AQAAAAIAAYagAAAAEH4KpdUPhyNRmB7W+3DIzAWD1YyON6ill7LLIKKtOSccgGF0AcjuLPO14nbYhu2mRw==" });

            migrationBuilder.CreateIndex(
                name: "IX_TagPositions_PairAntennaId",
                table: "TagPositions",
                column: "PairAntennaId");

            migrationBuilder.AddForeignKey(
                name: "FK_TagPositions_PairAntennas_PairAntennaId",
                table: "TagPositions",
                column: "PairAntennaId",
                principalTable: "PairAntennas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TagPositions_PairAntennas_PairAntennaId",
                table: "TagPositions");

            migrationBuilder.DropIndex(
                name: "IX_TagPositions_PairAntennaId",
                table: "TagPositions");

            migrationBuilder.DropColumn(
                name: "PairAntennaId",
                table: "TagPositions");

            migrationBuilder.RenameColumn(
                name: "Timestamp",
                table: "TagPositions",
                newName: "DateTime");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: new Guid("15c86f2f-7c05-4590-b7bb-1337c0055db9"),
                column: "ConcurrencyStamp",
                value: "158e2138-51af-46de-85cf-34136ebbe80e");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: new Guid("d4e1506b-76f9-4774-b6d1-3a57ddb47f32"),
                column: "ConcurrencyStamp",
                value: "546c2279-956c-421e-b034-2ff4edbd03b6");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                columns: new[] { "ConcurrencyStamp", "PasswordHash" },
                values: new object[] { "f2d3ca9f-fc88-4130-aa4f-ba05f61efebc", "AQAAAAEAACcQAAAAECPr/pTVV4qVKfnOmLOAeR9+HH4Z0oJZEyvHFL2LfYSXpotBz3Kn1FjwFWB5ZaSYLw==" });
        }
    }
}
