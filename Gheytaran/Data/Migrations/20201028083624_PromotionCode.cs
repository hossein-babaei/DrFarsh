using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class PromotionCode : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PromotionCodeId",
                schema: "dbo",
                table: "Order",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PromotionCode",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(maxLength: 128, nullable: false),
                    Code = table.Column<string>(maxLength: 12, nullable: false),
                    CreateDate = table.Column<DateTime>(nullable: false),
                    ExpireDate = table.Column<DateTime>(nullable: false),
                    Amount = table.Column<double>(nullable: false),
                    Type = table.Column<byte>(nullable: false),
                    CartMinimum = table.Column<double>(nullable: true),
                    CartMaximum = table.Column<double>(nullable: true),
                    Status = table.Column<bool>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PromotionCode", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Order_PromotionCodeId",
                schema: "dbo",
                table: "Order",
                column: "PromotionCodeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Order_PromotionCode_PromotionCodeId",
                schema: "dbo",
                table: "Order",
                column: "PromotionCodeId",
                principalSchema: "dbo",
                principalTable: "PromotionCode",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Order_PromotionCode_PromotionCodeId",
                schema: "dbo",
                table: "Order");

            migrationBuilder.DropTable(
                name: "PromotionCode",
                schema: "dbo");

            migrationBuilder.DropIndex(
                name: "IX_Order_PromotionCodeId",
                schema: "dbo",
                table: "Order");

            migrationBuilder.DropColumn(
                name: "PromotionCodeId",
                schema: "dbo",
                table: "Order");
        }
    }
}
