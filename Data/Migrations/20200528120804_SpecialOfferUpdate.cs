using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Bioop.Data.Migrations
{
    public partial class SpecialOfferUpdate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastActive",
                schema: "dbo",
                table: "SpecialOfferQueue",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Status",
                schema: "dbo",
                table: "SpecialOfferQueue",
                nullable: false,
                defaultValue: false);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastActive",
                schema: "dbo",
                table: "SpecialOfferQueue");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "dbo",
                table: "SpecialOfferQueue");
        }
    }
}
