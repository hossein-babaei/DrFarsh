using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class ConfigZarinpal : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Mobile",
                schema: "dbo",
                table: "Config",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ZarinpalMerchant",
                schema: "dbo",
                table: "Config",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ZarinpalMode",
                schema: "dbo",
                table: "Config",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ZarinpalUrl",
                schema: "dbo",
                table: "Config",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Mobile",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "ZarinpalMerchant",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "ZarinpalMode",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "ZarinpalUrl",
                schema: "dbo",
                table: "Config");
        }
    }
}
