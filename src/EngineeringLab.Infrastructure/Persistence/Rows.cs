namespace EngineeringLab.Infrastructure.Persistence;

/// <summary>One account, node and delivery period. Every settlement statement for that period hangs off this row.</summary>
public sealed class DeliveryPeriodRow
{
    public Guid Id { get; set; }
    public required string AccountId { get; set; }
    public required string NodeId { get; set; }

    /// <summary>The start of the delivery period, in UTC.</summary>
    public DateTimeOffset PeriodStart { get; set; }

    /// <summary>The end of the delivery period, in UTC. Always after the start.</summary>
    public DateTimeOffset PeriodEnd { get; set; }

    public List<SettlementStatementRow> Statements { get; set; } = [];
}

/// <summary>
/// One settlement statement for a delivery period: the calculated figures and a snapshot of the exact inputs used.
/// Rows are only ever added, never changed, so an earlier statement can always be explained.
/// </summary>
public sealed class SettlementStatementRow
{
    public Guid Id { get; set; }
    public Guid DeliveryPeriodId { get; set; }
    public DeliveryPeriodRow? DeliveryPeriod { get; set; }

    public int StatementVersion { get; set; }

    /// <summary>Which meter-data file produced this statement. Null for the first statement.</summary>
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

    /// <summary>Net settlement minus the prior statement's net settlement. Null for the first statement.</summary>
    public decimal? RestatementDeltaCad { get; set; }

    /// <summary>The trades, prices and meter readings used, as JSON.</summary>
    public required string InputsJson { get; set; }

    public DateTimeOffset RecordedAt { get; set; }
}
