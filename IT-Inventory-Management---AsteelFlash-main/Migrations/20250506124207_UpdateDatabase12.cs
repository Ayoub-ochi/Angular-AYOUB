using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITStockM.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDatabase12 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IrreparableQuantity",
                schema: "dbo",
                table: "Materiel",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Repairing_Quantity",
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
                name: "IrreparableQuantity",
                schema: "dbo",
                table: "Materiel");

            migrationBuilder.DropColumn(
                name: "Repairing_Quantity",
                schema: "dbo",
                table: "Materiel");
        }
    }
}
