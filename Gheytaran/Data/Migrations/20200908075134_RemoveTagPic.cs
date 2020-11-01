using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class RemoveTagPic : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductAttr_AttrValue_ValueId",
                schema: "dbo",
                table: "ProductAttr");

            migrationBuilder.DropColumn(
                name: "Picture",
                schema: "dbo",
                table: "Tag");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductAttr_AttrValue_ValueId",
                schema: "dbo",
                table: "ProductAttr",
                column: "ValueId",
                principalSchema: "dbo",
                principalTable: "AttrValue",
                principalColumn: "Id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductAttr_AttrValue_ValueId",
                schema: "dbo",
                table: "ProductAttr");

            migrationBuilder.AddColumn<string>(
                name: "Picture",
                schema: "dbo",
                table: "Tag",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductAttr_AttrValue_ValueId",
                schema: "dbo",
                table: "ProductAttr",
                column: "ValueId",
                principalSchema: "dbo",
                principalTable: "AttrValue",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
