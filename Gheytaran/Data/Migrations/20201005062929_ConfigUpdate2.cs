using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class ConfigUpdate2 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AboutUsContent",
                schema: "dbo",
                table: "Config",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AboutUsMetaDesc",
                schema: "dbo",
                table: "Config",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AboutUsTitle",
                schema: "dbo",
                table: "Config",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BlogMetaDesc",
                schema: "dbo",
                table: "Config",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BlogTitle",
                schema: "dbo",
                table: "Config",
                maxLength: 256,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AboutUsContent",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "AboutUsMetaDesc",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "AboutUsTitle",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "BlogMetaDesc",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "BlogTitle",
                schema: "dbo",
                table: "Config");
        }
    }
}
