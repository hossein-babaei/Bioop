using Microsoft.EntityFrameworkCore.Migrations;

namespace Bioop.Data.Migrations
{
    public partial class OrderDetailUpdate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Color",
                schema: "dbo",
                table: "OrderDetail",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Size",
                schema: "dbo",
                table: "OrderDetail",
                maxLength: 128,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Color",
                schema: "dbo",
                table: "OrderDetail");

            migrationBuilder.DropColumn(
                name: "Size",
                schema: "dbo",
                table: "OrderDetail");
        }
    }
}
