using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EngineeringLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreateSettlementTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "settlement_hours",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<string>(type: "text", nullable: false),
                    node_id = table.Column<string>(type: "text", nullable: false),
                    delivery_hour = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_settlement_hours", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "settlement_runs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    settlement_hour_id = table.Column<Guid>(type: "uuid", nullable: false),
                    run_version = table.Column<int>(type: "integer", nullable: false),
                    source_file_id = table.Column<string>(type: "text", nullable: true),
                    idempotency_key = table.Column<string>(type: "text", nullable: false),
                    da_scheduled_mwh = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    rt_actual_mwh = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    imbalance_mwh = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    da_lmp = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    rt_lmp = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    da_charge_cad = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    imbalance_charge_cad = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    fin_swap_pnl_cad = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    net_settlement_cad = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    restatement_delta_cad = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    inputs = table.Column<string>(type: "jsonb", nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_settlement_runs", x => x.id);
                    table.ForeignKey(
                        name: "FK_settlement_runs_settlement_hours_settlement_hour_id",
                        column: x => x.settlement_hour_id,
                        principalTable: "settlement_hours",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_settlement_hours_account_id_node_id_delivery_hour",
                table: "settlement_hours",
                columns: new[] { "account_id", "node_id", "delivery_hour" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_settlement_runs_settlement_hour_id_run_version",
                table: "settlement_runs",
                columns: new[] { "settlement_hour_id", "run_version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "settlement_runs");

            migrationBuilder.DropTable(
                name: "settlement_hours");
        }
    }
}
