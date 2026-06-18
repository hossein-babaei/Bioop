using Microsoft.EntityFrameworkCore.Migrations;

namespace Bioop.Data.Migrations
{
    public partial class ContactConfig : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContactMetaDesc",
                schema: "dbo",
                table: "Config",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactTitle",
                schema: "dbo",
                table: "Config",
                maxLength: 256,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContactMetaDesc",
                schema: "dbo",
                table: "Config");

            migrationBuilder.DropColumn(
                name: "ContactTitle",
                schema: "dbo",
                table: "Config");
        }
    }
}
