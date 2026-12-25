namespace EngineeringLab.Application.Settlement;

/// <summary>Where settlement statements are kept. Implemented in Infrastructure.</summary>
public interface ISettlementStatementStore
{
    /// <summary>Creates the delivery period and stores its first statement. Throws <see cref="PeriodAlreadySettledException"/> if the period exists.</summary>
    Task<StoredPeriod> AddPeriodWithFirstStatementAsync(
        string accountId,
        string nodeId,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        StoredStatement firstStatement,
        CancellationToken cancellationToken);

    /// <summary>Adds a statement to a delivery period that already exists.</summary>
    Task AddStatementAsync(Guid deliveryPeriodId, StoredStatement statement, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes every delivery period and statement. Only for starting a lesson again on a developer machine: the system otherwise never
    /// deletes a statement.
    /// </summary>
    Task ResetAllAsync(CancellationToken cancellationToken);

    /// <summary>The most recently settled delivery periods, newest first.</summary>
    Task<IReadOnlyList<StoredPeriodSummary>> ListRecentAsync(int limit, CancellationToken cancellationToken);

    /// <summary>The delivery period and all its statements, or null if there is no such period.</summary>
    Task<StoredPeriod?> FindAsync(Guid deliveryPeriodId, CancellationToken cancellationToken);
}
