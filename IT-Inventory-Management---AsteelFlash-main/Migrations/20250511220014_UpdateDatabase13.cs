using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITStockM.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDatabase13 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Condition",
                schema: "dbo",
                table: "Materiel");

            migrationBuilder.DropColumn(
                name: "IsAssigned",
                schema: "dbo",
                table: "Materiel");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Condition",
                schema: "dbo",
                table: "Materiel",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsAssigned",
                schema: "dbo",
                table: "Materiel",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
