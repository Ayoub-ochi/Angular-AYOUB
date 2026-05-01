using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITStockM.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDatabase3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DeliveryOrderMateriel",
                schema: "dbo",
                columns: table => new
                {
                    MaterielId = table.Column<int>(type: "int", nullable: false),
                    DeliveryOrderNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Qte = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryOrderMateriel", x => new { x.MaterielId, x.DeliveryOrderNumber });
                    table.ForeignKey(
                        name: "FK_DeliveryOrderMateriel_DeliveryOrder_DeliveryOrderNumber",
                        column: x => x.DeliveryOrderNumber,
                        principalSchema: "dbo",
                        principalTable: "DeliveryOrder",
                        principalColumn: "DeleveryOrderNumber",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DeliveryOrderMateriel_Materiel_MaterielId",
                        column: x => x.MaterielId,
                        principalSchema: "dbo",
                        principalTable: "Materiel",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryOrderMateriel_DeliveryOrderNumber",
                schema: "dbo",
                table: "DeliveryOrderMateriel",
                column: "DeliveryOrderNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DeliveryOrderMateriel",
                schema: "dbo");
        }
    }
}
