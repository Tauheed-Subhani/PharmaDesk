using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmaDesk.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicineRowVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Medicines",
                type: "rowversion",
                rowVersion: true,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Medicines");
        }
    }
}
