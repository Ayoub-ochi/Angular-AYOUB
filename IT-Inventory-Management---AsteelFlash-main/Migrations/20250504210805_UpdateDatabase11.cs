using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITStockM.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDatabase11 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Quantity",
                schema: "dbo",
                table: "Materiel",
                newName: "QuantityPDRStock");

            migrationBuilder.AddColumn<int>(
                name: "QuantityITStock",
                schema: "dbo",
                table: "Materiel",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "QuantityITStock",
                schema: "dbo",
                table: "Materiel");

            migrationBuilder.RenameColumn(
                name: "QuantityPDRStock",
                schema: "dbo",
                table: "Materiel",
                newName: "Quantity");
        }
    }
}
