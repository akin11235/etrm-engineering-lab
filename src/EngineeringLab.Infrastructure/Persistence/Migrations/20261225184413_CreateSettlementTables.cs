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
                name: "delivery_periods",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<string>(type: "text", nullable: false),
                    node_id = table.Column<string>(type: "text", nullable: false),
                    period_start = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    period_end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_delivery_periods", x => x.id);
                    table.CheckConstraint("ck_delivery_periods_end_after_start", "period_end > period_start");
                });

            migrationBuilder.CreateTable(
                name: "settlement_statements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    delivery_period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    statement_version = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("PK_settlement_statements", x => x.id);
                    table.ForeignKey(
                        name: "FK_settlement_statements_delivery_periods_delivery_period_id",
                        column: x => x.delivery_period_id,
                        principalTable: "delivery_periods",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_delivery_periods_account_id_node_id_period_start",
                table: "delivery_periods",
                columns: new[] { "account_id", "node_id", "period_start" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_settlement_statements_delivery_period_id_statement_version",
                table: "settlement_statements",
                columns: new[] { "delivery_period_id", "statement_version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "settlement_statements");

            migrationBuilder.DropTable(
                name: "delivery_periods");
        }
    }
}
