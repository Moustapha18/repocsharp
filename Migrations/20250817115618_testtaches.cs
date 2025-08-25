using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RHWepApp1.Migrations
{
    /// <inheritdoc />
    public partial class testtaches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DateEcheance",
                table: "Taches");

            migrationBuilder.DropColumn(
                name: "EstTerminee",
                table: "Taches");

            migrationBuilder.DropColumn(
                name: "Titre",
                table: "Taches");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Taches",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Taches",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DateEcheance",
                table: "Taches",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EstTerminee",
                table: "Taches",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Titre",
                table: "Taches",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
