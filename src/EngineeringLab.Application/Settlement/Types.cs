using EngineeringLab.Domain.Settlement;

namespace EngineeringLab.Application.Settlement;

/// <summary>Everything needed to settle one hour for the first time.</summary>
public sealed record SettleHourCommand(
    string AccountId,
    string NodeId,
    DateTimeOffset DeliveryHour,
    IReadOnlyList<Trade> Trades,
    LmpPrice DaPrice,
    LmpPrice RtPrice,
    IReadOnlyList<MeterInterval> MeterIntervals,
    IReadOnlyList<decimal>? RtIntervalPrices);

/// <summary>The exact inputs a run used. Stored with the run so it can be explained or reproduced later.</summary>
public sealed record InputsSnapshot(
    IReadOnlyList<Trade> Trades,
    LmpPrice DaPrice,
    LmpPrice RtPrice,
    IReadOnlyList<MeterInterval> MeterIntervals,
    IReadOnlyList<decimal>? RtIntervalPrices);

/// <summary>One stored settlement run.</summary>
public sealed record StoredRun(
    HourlySettlementStatement Statement,
    string? SourceFileId,
    decimal? RestatementDeltaCad,
    InputsSnapshot Inputs,
    DateTimeOffset RecordedAt);

/// <summary>An account, node and delivery hour, with every run stored for it, oldest first.</summary>
public sealed record StoredHour(
    Guid Id,
    string AccountId,
    string NodeId,
    DateTimeOffset DeliveryHour,
    IReadOnlyList<StoredRun> Runs);

/// <summary>One line in the list of settled hours.</summary>
public sealed record StoredHourSummary(
    Guid Id,
    string AccountId,
    string NodeId,
    DateTimeOffset DeliveryHour,
    int RunCount,
    decimal LatestNetSettlementCad);

/// <summary>The outcome of a corrected file: the run it belongs to, and whether this call created it.</summary>
public sealed record RevisionResult(StoredRun Run, bool Created);

/// <summary>A source file id has already been received for this hour, with different readings.</summary>
public sealed class SourceFileConflictException(string message) : Exception(message);

/// <summary>The store found that this hour already has a run from this source file. Another request got there first.</summary>
public sealed class DuplicateSourceFileException : Exception;

/// <summary>There is no settlement hour with that id.</summary>
public sealed class SettlementHourNotFoundException(string message) : Exception(message);

/// <summary>That account, node and hour has already been settled.</summary>
public sealed class HourAlreadySettledException(string message) : Exception(message);
