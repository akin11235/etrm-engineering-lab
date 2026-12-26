using EngineeringLab.Domain.Settlement;

namespace EngineeringLab.Application.Settlement;

/// <summary>Everything needed to settle one delivery period for the first time.</summary>
public sealed record SettlePeriodCommand(
    string AccountId,
    string NodeId,
    DateTimeOffset PeriodStart,
    DateTimeOffset PeriodEnd,
    IReadOnlyList<Trade> Trades,
    LmpPrice DaPrice,
    LmpPrice RtPrice,
    IReadOnlyList<MeterInterval> MeterIntervals,
    IReadOnlyList<decimal>? RtIntervalPrices,
    string? SourceFileId = null);

/// <summary>The exact inputs a statement used. Stored with the statement so it can be explained or reproduced later.</summary>
public sealed record InputsSnapshot(
    IReadOnlyList<Trade> Trades,
    LmpPrice DaPrice,
    LmpPrice RtPrice,
    IReadOnlyList<MeterInterval> MeterIntervals,
    IReadOnlyList<decimal>? RtIntervalPrices);

/// <summary>One stored settlement statement: the calculated figures for a delivery period, and the inputs used.</summary>
public sealed record StoredStatement(
    HourlySettlementStatement Statement,
    string? SourceFileId,
    decimal? RestatementDeltaCad,
    InputsSnapshot Inputs,
    DateTimeOffset RecordedAt);

/// <summary>An account, node and delivery period, with every settlement statement stored for it, oldest first.</summary>
public sealed record StoredPeriod(
    Guid Id,
    string AccountId,
    string NodeId,
    DateTimeOffset PeriodStart,
    DateTimeOffset PeriodEnd,
    IReadOnlyList<StoredStatement> Statements);

/// <summary>One line in the list of settled delivery periods.</summary>
public sealed record StoredPeriodSummary(
    Guid Id,
    string AccountId,
    string NodeId,
    DateTimeOffset PeriodStart,
    DateTimeOffset PeriodEnd,
    int StatementCount,
    decimal LatestNetSettlementCad);

/// <summary>The outcome of a corrected file: the statement it belongs to, and whether this call created it.</summary>
public sealed record RevisionResult(StoredStatement Statement, bool Created);

/// <summary>A source file id has already been received for this delivery period, with different readings.</summary>
public sealed class SourceFileConflictException(string message) : Exception(message);

/// <summary>The store found that this delivery period already has a statement from this source file. Another request got there first.</summary>
public sealed class DuplicateSourceFileException : Exception;

/// <summary>There is no delivery period with that id.</summary>
public sealed class DeliveryPeriodNotFoundException(string message) : Exception(message);

/// <summary>That account, node and delivery period has already been settled.</summary>
public sealed class PeriodAlreadySettledException(string message) : Exception(message);
