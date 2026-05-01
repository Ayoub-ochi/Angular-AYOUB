using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITStockM.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDatabase4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Materiel_DeliveryOrder_DeliveryOrderDeleveryOrderNumber",
                schema: "dbo",
                table: "Materiel");

            migrationBuilder.DropIndex(
                name: "IX_Materiel_DeliveryOrderDeleveryOrderNumber",
                schema: "dbo",
                table: "Materiel");

            migrationBuilder.DropColumn(
                name: "DeliveryOrderDeleveryOrderNumber",
                schema: "dbo",
                table: "Materiel");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeliveryOrderDeleveryOrderNumber",
                schema: "dbo",
                table: "Materiel",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Materiel_DeliveryOrderDeleveryOrderNumber",
                schema: "dbo",
                table: "Materiel",
                column: "DeliveryOrderDeleveryOrderNumber");

            migrationBuilder.AddForeignKey(
                name: "FK_Materiel_DeliveryOrder_DeliveryOrderDeleveryOrderNumber",
                schema: "dbo",
                table: "Materiel",
                column: "DeliveryOrderDeleveryOrderNumber",
                principalSchema: "dbo",
                principalTable: "DeliveryOrder",
                principalColumn: "DeleveryOrderNumber");
        }
    }
}
