using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITStockM.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDatabase6 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EmployeeId",
                schema: "dbo",
                table: "DeliveryOrder",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryOrder_EmployeeId",
                schema: "dbo",
                table: "DeliveryOrder",
                column: "EmployeeId");

            migrationBuilder.AddForeignKey(
                name: "FK_DeliveryOrder_Employee_EmployeeId",
                schema: "dbo",
                table: "DeliveryOrder",
                column: "EmployeeId",
                principalSchema: "dbo",
                principalTable: "Employee",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DeliveryOrder_Employee_EmployeeId",
                schema: "dbo",
                table: "DeliveryOrder");

            migrationBuilder.DropIndex(
                name: "IX_DeliveryOrder_EmployeeId",
                schema: "dbo",
                table: "DeliveryOrder");

            migrationBuilder.DropColumn(
                name: "EmployeeId",
                schema: "dbo",
                table: "DeliveryOrder");
        }
    }
}
