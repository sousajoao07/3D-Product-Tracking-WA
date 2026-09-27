using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _3DTrackingProducts.Api.Migrations
{
    /// <inheritdoc />
    public partial class RemoveControlTagPosition : Migration
    {
        // The AspNetUsers seed re-hashes the admin password with a fresh salt on every model build,
        // so EF scaffolds an UpdateData for it into whatever migration comes next. It is unrelated
        // to this change and has been removed.

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PositionX",
                table: "ControlTags");

            migrationBuilder.DropColumn(
                name: "PositionY",
                table: "ControlTags");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "PositionX",
                table: "ControlTags",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "PositionY",
                table: "ControlTags",
                type: "float",
                nullable: false,
                defaultValue: 0.0);
        }
    }
}
