namespace EngineeringLab.Infrastructure.Persistence;

/// <summary>One account, node and delivery hour. Every run for that hour hangs off this row.</summary>
public sealed class SettlementHourRow
{
    public Guid Id { get; set; }
    public required string AccountId { get; set; }
    public required string NodeId { get; set; }

    /// <summary>The start of the delivery hour, in UTC.</summary>
    public DateTimeOffset DeliveryHour { get; set; }

    public List<SettlementRunRow> Runs { get; set; } = [];
}

/// <summary>
/// One settlement run for an hour: the statement figures and a snapshot of the exact inputs used.
/// Rows are only ever added, never changed, so an earlier run can always be explained.
/// </summary>
public sealed class SettlementRunRow
{
    public Guid Id { get; set; }
    public Guid SettlementHourId { get; set; }
    public SettlementHourRow? SettlementHour { get; set; }

    public int RunVersion { get; set; }

    /// <summary>Which meter-data file produced this run. Null for the first run. Lesson 8 is about this column.</summary>
    public string? SourceFileId { get; set; }

    public required string IdempotencyKey { get; set; }
    public decimal DaScheduledMwh { get; set; }
    public decimal RtActualMwh { get; set; }
    public decimal ImbalanceMwh { get; set; }
    public decimal DaLmp { get; set; }
    public decimal RtLmp { get; set; }
    public decimal DaChargeCad { get; set; }
    public decimal ImbalanceChargeCad { get; set; }
    public decimal FinSwapPnlCad { get; set; }
    public decimal NetSettlementCad { get; set; }

    /// <summary>Net settlement minus the prior run's net settlement. Null for the first run.</summary>
    public decimal? RestatementDeltaCad { get; set; }

    /// <summary>The trades, prices and meter readings used, as JSON.</summary>
    public required string InputsJson { get; set; }

    public DateTimeOffset RecordedAt { get; set; }
}
