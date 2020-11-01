using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class OrderDetailUpdate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderDetail_Order_OrderId",
                schema: "dbo",
                table: "OrderDetail");

            migrationBuilder.AlterColumn<string>(
                name: "OrderId",
                schema: "dbo",
                table: "OrderDetail",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderDetail_Order_OrderId",
                schema: "dbo",
                table: "OrderDetail",
                column: "OrderId",
                principalSchema: "dbo",
                principalTable: "Order",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderDetail_Order_OrderId",
                schema: "dbo",
                table: "OrderDetail");

            migrationBuilder.AlterColumn<string>(
                name: "OrderId",
                schema: "dbo",
                table: "OrderDetail",
                type: "nvarchar(50)",
                nullable: true,
                oldClrType: typeof(string),
                oldMaxLength: 50);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderDetail_Order_OrderId",
                schema: "dbo",
                table: "OrderDetail",
                column: "OrderId",
                principalSchema: "dbo",
                principalTable: "Order",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
