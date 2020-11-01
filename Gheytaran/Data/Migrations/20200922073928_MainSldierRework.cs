using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class MainSldierRework : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.AddColumn<string>(
                name: "ImageSm",
                schema: "dbo",
                table: "MainSlider",
                maxLength: 50,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImageSm",
                schema: "dbo",
                table: "MainSlider");

            migrationBuilder.AddColumn<string>(
                name: "ButtonText",
                schema: "dbo",
                table: "MainSlider",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                schema: "dbo",
                table: "MainSlider",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<byte>(
                name: "Template",
                schema: "dbo",
                table: "MainSlider",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);
        }
    }
}
