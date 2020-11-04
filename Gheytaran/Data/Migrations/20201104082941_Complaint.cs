using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Gheytaran.Data.Migrations
{
    public partial class Complaint : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Complaint",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(maxLength: 256, nullable: false),
                    Email = table.Column<string>(maxLength: 256, nullable: true),
                    Subject = table.Column<string>(maxLength: 256, nullable: false),
                    ComplaintText = table.Column<string>(maxLength: 1024, nullable: false),
                    PhoneNumber = table.Column<string>(maxLength: 11, nullable: false),
                    IsRead = table.Column<bool>(nullable: false),
                    CreateDate = table.Column<DateTime>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Complaint", x => x.Id);
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Complaint",
                schema: "dbo");
        }
    }
}
