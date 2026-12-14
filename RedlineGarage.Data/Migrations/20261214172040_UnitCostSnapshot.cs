using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RedlineGarage.Data.Migrations
{
    /// <inheritdoc />
    public partial class UnitCostSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "UnitCostAtTime",
                table: "PartUsages",
                type: "decimal(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UnitCostAtTime",
                table: "PartUsages");
        }
    }
}
