using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class UserFeedbackSliderSort : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "Sort",
                schema: "dbo",
                table: "UsersFeedbackSlider",
                nullable: false,
                defaultValue: (byte)0);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Sort",
                schema: "dbo",
                table: "UsersFeedbackSlider");
        }
    }
}
