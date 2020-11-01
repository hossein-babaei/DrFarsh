using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class ProductRelatedRelation : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Product_ProductRelated_ProductRelatedId",
                schema: "dbo",
                table: "Product");

            migrationBuilder.AlterColumn<int>(
                name: "ProductRelatedId",
                schema: "dbo",
                table: "Product",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddForeignKey(
                name: "FK_Product_ProductRelated_ProductRelatedId",
                schema: "dbo",
                table: "Product",
                column: "ProductRelatedId",
                principalSchema: "dbo",
                principalTable: "ProductRelated",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Product_ProductRelated_ProductRelatedId",
                schema: "dbo",
                table: "Product");

            migrationBuilder.AlterColumn<int>(
                name: "ProductRelatedId",
                schema: "dbo",
                table: "Product",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Product_ProductRelated_ProductRelatedId",
                schema: "dbo",
                table: "Product",
                column: "ProductRelatedId",
                principalSchema: "dbo",
                principalTable: "ProductRelated",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
