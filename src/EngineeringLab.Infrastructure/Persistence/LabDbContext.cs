using Microsoft.EntityFrameworkCore;

namespace EngineeringLab.Infrastructure.Persistence;

public sealed class LabDbContext(DbContextOptions<LabDbContext> options) : DbContext(options)
{
    public const string SourceFileIndexName = "ux_settlement_runs_hour_source_file";

    public DbSet<SettlementHourRow> SettlementHours => Set<SettlementHourRow>();
    public DbSet<SettlementRunRow> SettlementRuns => Set<SettlementRunRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<SettlementHourRow>(e =>
        {
            e.ToTable("settlement_hours");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AccountId).HasColumnName("account_id");
            e.Property(x => x.NodeId).HasColumnName("node_id");
            e.Property(x => x.DeliveryHour).HasColumnName("delivery_hour");
            e.HasIndex(x => new { x.AccountId, x.NodeId, x.DeliveryHour }).IsUnique();
        });

        modelBuilder.Entity<SettlementRunRow>(e =>
        {
            e.ToTable("settlement_runs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SettlementHourId).HasColumnName("settlement_hour_id");
            e.Property(x => x.RunVersion).HasColumnName("run_version");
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

            e.HasOne(x => x.SettlementHour).WithMany(h => h.Runs).HasForeignKey(x => x.SettlementHourId).OnDelete(DeleteBehavior.Restrict);
            // One run per version per hour.
            // And one run per source file per hour: a meter file that arrives again must not create another run.
            e.HasIndex(x => new { x.SettlementHourId, x.SourceFileId }).IsUnique().HasDatabaseName(SourceFileIndexName);
            e.HasIndex(x => new { x.SettlementHourId, x.RunVersion }).IsUnique();
        });
    }
}
