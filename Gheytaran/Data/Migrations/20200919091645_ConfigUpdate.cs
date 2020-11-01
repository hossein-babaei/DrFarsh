using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class ConfigUpdate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContactContent",
                schema: "dbo",
                table: "Config",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MapUrl",
                schema: "dbo",
                table: "Config",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Whatsapp",
                schema: "dbo",
                table: "Config",
                maxLength: 256,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContactContent",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "MapUrl",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "Whatsapp",
                schema: "dbo",
                table: "Config");
        }
    }
}
