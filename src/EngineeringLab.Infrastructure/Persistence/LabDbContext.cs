using Microsoft.EntityFrameworkCore;

namespace EngineeringLab.Infrastructure.Persistence;

public sealed class LabDbContext(DbContextOptions<LabDbContext> options) : DbContext(options)
{
    public const string SourceFileIndexName = "ux_settlement_statements_period_source_file";

    public DbSet<DeliveryPeriodRow> DeliveryPeriods => Set<DeliveryPeriodRow>();
    public DbSet<SettlementStatementRow> SettlementStatements => Set<SettlementStatementRow>();
    public DbSet<MeterFileRow> MeterFiles => Set<MeterFileRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<DeliveryPeriodRow>(e =>
        {
            e.ToTable("delivery_periods", t => t.HasCheckConstraint("ck_delivery_periods_end_after_start", "period_end > period_start"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AccountId).HasColumnName("account_id");
            e.Property(x => x.NodeId).HasColumnName("node_id");
            e.Property(x => x.PeriodStart).HasColumnName("period_start");
            e.Property(x => x.PeriodEnd).HasColumnName("period_end");
            e.HasIndex(x => new { x.AccountId, x.NodeId, x.PeriodStart }).IsUnique();
        });

        modelBuilder.Entity<SettlementStatementRow>(e =>
        {
            e.ToTable("settlement_statements");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DeliveryPeriodId).HasColumnName("delivery_period_id");
            e.Property(x => x.StatementVersion).HasColumnName("statement_version");
            e.Property(x => x.SourceFileId).HasColumnName("source_file_id");
            e.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key");
            e.Property(x => x.DaScheduledMwh).HasColumnName("da_scheduled_mwh").HasPrecision(18, 4);
            e.Property(x => x.RtActualMwh).HasColumnName("rt_actual_mwh").HasPrecision(18, 4);
            e.Property(x => x.ImbalanceMwh).HasColumnName("imbalance_mwh").HasPrecision(18, 4);
            e.Property(x => x.DaLmp).HasColumnName("da_lmp").HasPrecision(18, 4);
            e.Property(x => x.RtLmp).HasColumnName("rt_lmp").HasPrecision(18, 4);
            e.Property(x => x.DaChargeCad).HasColumnName("da_charge_cad").HasPrecision(18, 4);
            e.Property(x => x.ImbalanceChargeCad).HasColumnName("imbalance_charge_cad").HasPrecision(18, 4);
            e.Property(x => x.FinSwapPnlCad).HasColumnName("fin_swap_pnl_cad").HasPrecision(18, 4);
            e.Property(x => x.NetSettlementCad).HasColumnName("net_settlement_cad").HasPrecision(18, 4);
            e.Property(x => x.RestatementDeltaCad).HasColumnName("restatement_delta_cad").HasPrecision(18, 4);
            e.Property(x => x.InputsJson).HasColumnName("inputs").HasColumnType("jsonb");
            e.Property(x => x.RecordedAt).HasColumnName("recorded_at");

            e.HasOne(x => x.DeliveryPeriod).WithMany(p => p.Statements).HasForeignKey(x => x.DeliveryPeriodId).OnDelete(DeleteBehavior.Restrict);
            // One statement per version per delivery period.
            // And one statement per source file per period: a meter file that arrives again must not create another statement.
            e.HasIndex(x => new { x.DeliveryPeriodId, x.SourceFileId }).IsUnique().HasDatabaseName(SourceFileIndexName);
            e.HasIndex(x => new { x.DeliveryPeriodId, x.StatementVersion }).IsUnique();
        });

        // The external meter data provider's own table, in its own schema so it is plainly not part of the ETRM.
        modelBuilder.Entity<MeterFileRow>(e =>
        {
            e.ToTable("meter_files", "sender");
            e.HasKey(x => x.FileId);
            e.Property(x => x.FileId).HasColumnName("file_id");
            e.Property(x => x.AccountId).HasColumnName("account_id");
            e.Property(x => x.NodeId).HasColumnName("node_id");
            e.Property(x => x.PeriodStart).HasColumnName("period_start");
            e.Property(x => x.PeriodEnd).HasColumnName("period_end");
            e.Property(x => x.FileType).HasColumnName("file_type");
            e.Property(x => x.TotalMwh).HasColumnName("total_mwh").HasPrecision(18, 4);
            e.Property(x => x.ReadingsJson).HasColumnName("readings").HasColumnType("jsonb");
            e.Property(x => x.TimesSent).HasColumnName("times_sent");
            e.Property(x => x.LastSentAt).HasColumnName("last_sent_at");
        });
    }
}
