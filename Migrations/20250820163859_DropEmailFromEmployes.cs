using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RHWepApp1.Migrations
{
    /// <inheritdoc />
    public partial class DropEmailFromEmployes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
        name: "Email",
        table: "Employes");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
        name: "Email",
        table: "Employes",
        type: "nvarchar(255)",
        nullable: false,
        defaultValue: ""); // pour rollback éventuel

        }
    }
}
