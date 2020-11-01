using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class BrandUpdate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Introduction",
                schema: "dbo",
                table: "Brand",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MetaDesc",
                schema: "dbo",
                table: "Brand",
                maxLength: 256,
                nullable: false,
                defaultValue: "");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Introduction",
                schema: "dbo",
                table: "Brand");

            migrationBuilder.DropColumn(
                name: "MetaDesc",
                schema: "dbo",
                table: "Brand");
        }
    }
}
