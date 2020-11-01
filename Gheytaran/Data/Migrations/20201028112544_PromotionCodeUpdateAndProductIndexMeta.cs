using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class PromotionCodeUpdateAndProductIndexMeta : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActiveForDiscounts",
                schema: "dbo",
                table: "PromotionCode",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IndexMeta",
                schema: "dbo",
                table: "Product",
                nullable: false,
                defaultValue: false);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsActiveForDiscounts",
                schema: "dbo",
                table: "PromotionCode");

            migrationBuilder.DropColumn(
                name: "IndexMeta",
                schema: "dbo",
                table: "Product");
        }
    }
}
