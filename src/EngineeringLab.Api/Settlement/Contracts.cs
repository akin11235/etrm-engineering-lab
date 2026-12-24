using System.Globalization;
using EngineeringLab.Application.Settlement;
using EngineeringLab.Domain.Settlement;

namespace EngineeringLab.Api.Settlement;

public sealed record SettleHourRequest(
    string AccountId,
    string NodeId,
    DateTimeOffset DeliveryHour,
    IReadOnlyList<Trade> Trades,
    LmpPrice DaPrice,
    LmpPrice RtPrice,
    IReadOnlyList<MeterInterval> MeterIntervals,
    IReadOnlyList<decimal>? RtIntervalPrices = null);

public sealed record ReviseHourRequest(string SourceFileId, IReadOnlyList<MeterInterval> MeterIntervals);

public sealed record SettlementHourSummaryResponse(
    Guid SettlementHourId,
    string AccountId,
    string NodeId,
    DateTimeOffset DeliveryHour,
    int RunCount,
    string LatestNetSettlementCad)
{
    public static SettlementHourSummaryResponse From(StoredHourSummary hour) => new(
        hour.Id,
        hour.AccountId,
        hour.NodeId,
        hour.DeliveryHour,
        hour.RunCount,
        hour.LatestNetSettlementCad.ToString("0.0000", CultureInfo.InvariantCulture));
}

public sealed record SettlementHourResponse(
    Guid SettlementHourId,
    string AccountId,
    string NodeId,
    DateTimeOffset DeliveryHour,
    IReadOnlyList<SettlementRunResponse> Runs)
{
    public static SettlementHourResponse From(StoredHour hour) => new(
        hour.Id,
        hour.AccountId,
        hour.NodeId,
        hour.DeliveryHour,
        [.. hour.Runs.Select(SettlementRunResponse.From)]);
}

/// <summary>One run. Money and volume figures are strings with four decimal places.</summary>
public sealed record SettlementRunResponse(
    int RunVersion,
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
    public static SettlementRunResponse From(StoredRun run) => new(
        run.Statement.RunVersion,
        run.SourceFileId,
        run.Statement.IdempotencyKey,
        Money(run.Statement.DaScheduledMwh),
        Money(run.Statement.RtActualMwh),
        Money(run.Statement.ImbalanceMwh),
        Money(run.Statement.DaLmp),
        Money(run.Statement.RtLmp),
        Money(run.Statement.DaChargeCad),
        Money(run.Statement.ImbalanceChargeCad),
        Money(run.Statement.FinSwapPnlCad),
        Money(run.Statement.NetSettlementCad),
        run.RestatementDeltaCad is { } delta ? Money(delta) : null,
        run.Inputs.MeterIntervals,
        run.RecordedAt);

    private static string Money(decimal value) => value.ToString("0.0000", CultureInfo.InvariantCulture);
}
