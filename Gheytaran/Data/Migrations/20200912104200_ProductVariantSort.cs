using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class ProductVariantSort : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "dbo",
                table: "ProductVariant");

            migrationBuilder.AddColumn<short>(
                name: "Sort",
                schema: "dbo",
                table: "ProductVariant",
                nullable: false,
                defaultValue: (short)0);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Sort",
                schema: "dbo",
                table: "ProductVariant");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "dbo",
                table: "ProductVariant",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
