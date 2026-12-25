using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EngineeringLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OneRunPerSourceFile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ux_settlement_statements_period_source_file",
                table: "settlement_statements",
                columns: new[] { "delivery_period_id", "source_file_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_settlement_statements_period_source_file",
                table: "settlement_statements");
        }
    }
}
