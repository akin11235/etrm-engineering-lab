namespace EngineeringLab.Application.Settlement;

/// <summary>Where settlement runs are kept. Implemented in Infrastructure.</summary>
public interface ISettlementRunStore
{
    /// <summary>Creates the hour and stores its first run. Throws <see cref="HourAlreadySettledException"/> if the hour exists.</summary>
    Task<StoredHour> AddHourWithFirstRunAsync(
        string accountId,
        string nodeId,
        DateTimeOffset deliveryHour,
        StoredRun firstRun,
        CancellationToken cancellationToken);

    /// <summary>Adds a run to an hour that already exists.</summary>
    Task AddRunAsync(Guid settlementHourId, StoredRun run, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes every hour and run. Only for starting a lesson again on a developer machine: the system otherwise never
    /// deletes a run.
    /// </summary>
    Task ResetAllAsync(CancellationToken cancellationToken);

    /// <summary>The most recently settled hours, newest first.</summary>
    Task<IReadOnlyList<StoredHourSummary>> ListRecentAsync(int limit, CancellationToken cancellationToken);

    /// <summary>The hour and all its runs, or null if there is no such hour.</summary>
    Task<StoredHour?> FindAsync(Guid settlementHourId, CancellationToken cancellationToken);
}
