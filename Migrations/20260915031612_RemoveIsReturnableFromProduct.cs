using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WMS_UnitedTracors_Blazor.Migrations
{
    /// <inheritdoc />
    public partial class RemoveIsReturnableFromProduct : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_returnable",
                table: "products");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "is_returnable",
                table: "products",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
