using System.Globalization;
using EngineeringLab.Application.Settlement;
using EngineeringLab.Domain.Settlement;

namespace EngineeringLab.Api.Settlement;

public sealed record SettlePeriodRequest(
    string AccountId,
    string NodeId,
    DateTimeOffset PeriodStart,
    DateTimeOffset PeriodEnd,
    IReadOnlyList<Trade> Trades,
    LmpPrice DaPrice,
    LmpPrice RtPrice,
    IReadOnlyList<MeterInterval> MeterIntervals,
    IReadOnlyList<decimal>? RtIntervalPrices = null,
    string? SourceFileId = null);

public sealed record ReviseStatementRequest(string SourceFileId, IReadOnlyList<MeterInterval> MeterIntervals);

public sealed record DeliveryPeriodSummaryResponse(
    Guid DeliveryPeriodId,
    string AccountId,
    string NodeId,
    DateTimeOffset PeriodStart,
    DateTimeOffset PeriodEnd,
    int StatementCount,
    string LatestNetSettlementCad)
{
    public static DeliveryPeriodSummaryResponse From(StoredPeriodSummary period) => new(
        period.Id,
        period.AccountId,
        period.NodeId,
        period.PeriodStart,
        period.PeriodEnd,
        period.StatementCount,
        period.LatestNetSettlementCad.ToString("0.0000", CultureInfo.InvariantCulture));
}

public sealed record DeliveryPeriodResponse(
    Guid DeliveryPeriodId,
    string AccountId,
    string NodeId,
    DateTimeOffset PeriodStart,
    DateTimeOffset PeriodEnd,
    IReadOnlyList<SettlementStatementResponse> Statements)
{
    public static DeliveryPeriodResponse From(StoredPeriod period) => new(
        period.Id,
        period.AccountId,
        period.NodeId,
        period.PeriodStart,
        period.PeriodEnd,
        [.. period.Statements.Select(SettlementStatementResponse.From)]);
}

/// <summary>One settlement statement. Money and volume figures are strings with four decimal places.</summary>
public sealed record SettlementStatementResponse(
    int StatementVersion,
    string? SourceFileId,
    string IdempotencyKey,
    string DaScheduledMwh,
    string RtActualMwh,
    string ImbalanceMwh,
    string DaLmp,
    string RtLmp,
    string DaChargeCad,
    string ImbalanceChargeCad,
    string FinSwapPnlCad,
    string NetSettlementCad,
    string? RestatementDeltaCad,
    IReadOnlyList<MeterInterval> MeterIntervals,
    DateTimeOffset RecordedAt)
{
    public static SettlementStatementResponse From(StoredStatement stored) => new(
        stored.Statement.RunVersion,
        stored.SourceFileId,
        stored.Statement.IdempotencyKey,
        Money(stored.Statement.DaScheduledMwh),
        Money(stored.Statement.RtActualMwh),
        Money(stored.Statement.ImbalanceMwh),
        Money(stored.Statement.DaLmp),
        Money(stored.Statement.RtLmp),
        Money(stored.Statement.DaChargeCad),
        Money(stored.Statement.ImbalanceChargeCad),
        Money(stored.Statement.FinSwapPnlCad),
        Money(stored.Statement.NetSettlementCad),
        stored.RestatementDeltaCad is { } delta ? Money(delta) : null,
        stored.Inputs.MeterIntervals,
        stored.RecordedAt);

    private static string Money(decimal value) => value.ToString("0.0000", CultureInfo.InvariantCulture);
}
