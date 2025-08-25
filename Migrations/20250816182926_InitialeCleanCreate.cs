using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RHWepApp1.Migrations
{
    /// <inheritdoc />
    public partial class InitialeCleanCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Taches_Employes_EmployeId",
                table: "Taches");

            migrationBuilder.DropColumn(
                name: "Etat",
                table: "Taches");

            migrationBuilder.RenameColumn(
                name: "Titre",
                table: "Taches",
                newName: "Statut");

            migrationBuilder.RenameColumn(
                name: "DateLimite",
                table: "Taches",
                newName: "DateCreation");

            migrationBuilder.AddColumn<DateTime>(
                name: "DateEcheance",
                table: "Taches",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DepartementId",
                table: "Taches",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EstTerminee",
                table: "Taches",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Nom",
                table: "Taches",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartementId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Users_Departements_DepartementId",
                        column: x => x.DepartementId,
                        principalTable: "Departements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Taches_DepartementId",
                table: "Taches",
                column: "DepartementId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_DepartementId",
                table: "Users",
                column: "DepartementId");

            migrationBuilder.AddForeignKey(
                name: "FK_Taches_Departements_DepartementId",
                table: "Taches",
                column: "DepartementId",
                principalTable: "Departements",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Taches_Employes_EmployeId",
                table: "Taches",
                column: "EmployeId",
                principalTable: "Employes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Taches_Departements_DepartementId",
                table: "Taches");

            migrationBuilder.DropForeignKey(
                name: "FK_Taches_Employes_EmployeId",
                table: "Taches");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Taches_DepartementId",
                table: "Taches");

            migrationBuilder.DropColumn(
                name: "DateEcheance",
                table: "Taches");

            migrationBuilder.DropColumn(
                name: "DepartementId",
                table: "Taches");

            migrationBuilder.DropColumn(
                name: "EstTerminee",
                table: "Taches");

            migrationBuilder.DropColumn(
                name: "Nom",
                table: "Taches");

            migrationBuilder.RenameColumn(
                name: "Statut",
                table: "Taches",
                newName: "Titre");

            migrationBuilder.RenameColumn(
                name: "DateCreation",
                table: "Taches",
                newName: "DateLimite");

            migrationBuilder.AddColumn<int>(
                name: "Etat",
                table: "Taches",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddForeignKey(
                name: "FK_Taches_Employes_EmployeId",
                table: "Taches",
                column: "EmployeId",
                principalTable: "Employes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
