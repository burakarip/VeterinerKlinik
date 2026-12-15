using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinik.Data.Migrations
{
    /// <inheritdoc />
    public partial class VeterinerMesaiEklendi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Eposta",
                table: "Veterinerler",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<TimeOnly>(
                name: "MesaiBaslangic",
                table: "Veterinerler",
                type: "TEXT",
                nullable: false,
                defaultValue: new TimeOnly(0, 0, 0));

            migrationBuilder.AddColumn<TimeOnly>(
                name: "MesaiBitis",
                table: "Veterinerler",
                type: "TEXT",
                nullable: false,
                defaultValue: new TimeOnly(0, 0, 0));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Eposta",
                table: "Veterinerler");

            migrationBuilder.DropColumn(
                name: "MesaiBaslangic",
                table: "Veterinerler");

            migrationBuilder.DropColumn(
                name: "MesaiBitis",
                table: "Veterinerler");
        }
    }
}
