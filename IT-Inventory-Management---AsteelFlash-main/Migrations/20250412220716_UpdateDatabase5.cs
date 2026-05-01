using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITStockM.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDatabase5 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "AssignedTo",
                schema: "dbo",
                table: "Assignment",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Assignment_AssignedTo",
                schema: "dbo",
                table: "Assignment",
                column: "AssignedTo");

            migrationBuilder.AddForeignKey(
                name: "FK_Assignment_Employee_AssignedTo",
                schema: "dbo",
                table: "Assignment",
                column: "AssignedTo",
                principalSchema: "dbo",
                principalTable: "Employee",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Assignment_Employee_AssignedTo",
                schema: "dbo",
                table: "Assignment");

            migrationBuilder.DropIndex(
                name: "IX_Assignment_AssignedTo",
                schema: "dbo",
                table: "Assignment");

            migrationBuilder.AlterColumn<string>(
                name: "AssignedTo",
                schema: "dbo",
                table: "Assignment",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
