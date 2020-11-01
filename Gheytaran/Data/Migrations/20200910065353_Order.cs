using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class Order : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SalesCount",
                schema: "dbo",
                table: "Product");

            migrationBuilder.AddColumn<int>(
                name: "SalesCount",
                schema: "dbo",
                table: "ProductVariant",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ButtonText",
                schema: "dbo",
                table: "MainSlider",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                schema: "dbo",
                table: "MainSlider",
                maxLength: 128,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "Template",
                schema: "dbo",
                table: "MainSlider",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "HomeActiveSliderCategoryId",
                schema: "dbo",
                table: "Config",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Order",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<string>(maxLength: 50, nullable: false),
                    Number = table.Column<string>(nullable: true),
                    CreateDate = table.Column<DateTime>(nullable: false),
                    LastUpdate = table.Column<DateTime>(nullable: false),
                    PaymentDate = table.Column<DateTime>(nullable: true),
                    AuthCode = table.Column<string>(maxLength: 128, nullable: true),
                    RefId = table.Column<string>(maxLength: 128, nullable: true),
                    PaymentAmount = table.Column<double>(nullable: true),
                    AdminId = table.Column<string>(nullable: true),
                    AdminName = table.Column<string>(nullable: true),
                    PostPrice = table.Column<double>(nullable: true),
                    AdditionalInfo = table.Column<string>(nullable: true),
                    TrackingCode = table.Column<string>(maxLength: 50, nullable: true),
                    Status = table.Column<byte>(nullable: false),
                    CookieValue = table.Column<string>(maxLength: 50, nullable: true),
                    UserId = table.Column<string>(maxLength: 450, nullable: true),
                    PaymentPortalId = table.Column<int>(nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Order", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Order_PaymentPortal_PaymentPortalId",
                        column: x => x.PaymentPortalId,
                        principalSchema: "dbo",
                        principalTable: "PaymentPortal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Order_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderDetail",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<string>(maxLength: 50, nullable: false),
                    Quantity = table.Column<int>(nullable: false),
                    Price = table.Column<double>(nullable: false),
                    Discount = table.Column<int>(nullable: false),
                    VariantId = table.Column<int>(nullable: false),
                    ProductId = table.Column<int>(nullable: false),
                    OrderId = table.Column<string>(nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderDetail", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderDetail_Order_OrderId",
                        column: x => x.OrderId,
                        principalSchema: "dbo",
                        principalTable: "Order",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderDetail_Product_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "dbo",
                        principalTable: "Product",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "Config",
                keyColumn: "Id",
                keyValue: 1,
                column: "HomeActiveSliderCategoryId",
                value: 1);

            migrationBuilder.CreateIndex(
                name: "IX_Order_PaymentPortalId",
                schema: "dbo",
                table: "Order",
                column: "PaymentPortalId");

            migrationBuilder.CreateIndex(
                name: "IX_Order_UserId",
                schema: "dbo",
                table: "Order",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderDetail_OrderId",
                schema: "dbo",
                table: "OrderDetail",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderDetail_ProductId",
                schema: "dbo",
                table: "OrderDetail",
                column: "ProductId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderDetail",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Order",
                schema: "dbo");

            migrationBuilder.DropColumn(
                name: "SalesCount",
                schema: "dbo",
                table: "ProductVariant");

            migrationBuilder.DropColumn(
                name: "ButtonText",
                schema: "dbo",
                table: "MainSlider");

            migrationBuilder.DropColumn(
                name: "Description",
                schema: "dbo",
                table: "MainSlider");

            migrationBuilder.DropColumn(
                name: "Template",
                schema: "dbo",
                table: "MainSlider");

            migrationBuilder.DropColumn(
                name: "HomeActiveSliderCategoryId",
                schema: "dbo",
                table: "Config");

            migrationBuilder.AddColumn<int>(
                name: "SalesCount",
                schema: "dbo",
                table: "Product",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
