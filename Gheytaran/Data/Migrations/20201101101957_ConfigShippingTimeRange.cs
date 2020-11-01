using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class ConfigShippingTimeRange : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OrderNotificationPhoneNumber",
                schema: "dbo",
                table: "Config",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ShippingTimeRange",
                schema: "dbo",
                table: "Config",
                maxLength: 128,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OrderNotificationPhoneNumber",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "ShippingTimeRange",
                schema: "dbo",
                table: "Config");
        }
    }
}
