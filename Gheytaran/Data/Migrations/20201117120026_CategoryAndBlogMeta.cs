using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class CategoryAndBlogMeta : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MetaDesc",
                schema: "dbo",
                table: "Category",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetaTitle",
                schema: "dbo",
                table: "Category",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetaTitle",
                schema: "dbo",
                table: "Blog",
                maxLength: 256,
                nullable: false,
                defaultValue: "");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MetaDesc",
                schema: "dbo",
                table: "Category");

            migrationBuilder.DropColumn(
                name: "MetaTitle",
                schema: "dbo",
                table: "Category");

            migrationBuilder.DropColumn(
                name: "MetaTitle",
                schema: "dbo",
                table: "Blog");
        }
    }
}
