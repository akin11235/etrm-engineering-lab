using EngineeringLab.Domain.Settlement;

namespace EngineeringLab.Application.Settlement;

public sealed class SettlementStatementService(ISettlementStatementStore store, TimeProvider clock)
{
    /// <summary>Settles a delivery period for the first time and stores it as statement 1.</summary>
    public async Task<StoredPeriod> SettlePeriodAsync(SettlePeriodCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.AccountId) || string.IsNullOrWhiteSpace(command.NodeId))
        {
            throw new InvalidSettlementInputException("An account id and a node id are required");
        }

        var periodStart = command.PeriodStart.ToUniversalTime();
        var periodEnd = command.PeriodEnd.ToUniversalTime();
        if (periodStart.Ticks % TimeSpan.TicksPerHour != 0)
        {
            throw new InvalidSettlementInputException("The period must start on the hour");
        }

        // The engine settles one hour at a time, so a period here is exactly one hour long.
        if (periodEnd - periodStart != TimeSpan.FromHours(1))
        {
            throw new InvalidSettlementInputException("The period must end one hour after it starts");
        }

        var statement = SettlementEngine.SettleHour(
            command.AccountId,
            command.NodeId,
            periodStart,
            command.Trades,
            command.DaPrice,
            command.RtPrice,
            command.MeterIntervals,
            runVersion: 1,
            rtIntervalPrices: command.RtIntervalPrices);

        var inputs = new InputsSnapshot(command.Trades, command.DaPrice, command.RtPrice, command.MeterIntervals, command.RtIntervalPrices);
        var stored = new StoredStatement(statement, SourceFileId: command.SourceFileId, RestatementDeltaCad: null, inputs, clock.GetUtcNow());

        return await store.AddPeriodWithFirstStatementAsync(command.AccountId, command.NodeId, periodStart, periodEnd, stored, cancellationToken);
    }

    /// <summary>
    /// A corrected meter file arrives for a delivery period that was already settled. Settles the period again with the new
    /// readings, as the next statement, and records the difference from the statement before it. A file already received is not
    /// applied twice: the statement it produced is returned. The same file id with different readings is refused.
    /// </summary>
    public async Task<RevisionResult> ReviseStatementAsync(
        Guid deliveryPeriodId,
        string sourceFileId,
        IReadOnlyList<MeterInterval> meterIntervals,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(meterIntervals);

        if (string.IsNullOrWhiteSpace(sourceFileId))
        {
            throw new InvalidSettlementInputException("A source file id is required");
        }

        var period = await store.FindAsync(deliveryPeriodId, cancellationToken)
            ?? throw new DeliveryPeriodNotFoundException($"No delivery period {deliveryPeriodId}");

        var prior = period.Statements[^1];
        var inputs = prior.Inputs with { MeterIntervals = meterIntervals };
        var statement = SettlementEngine.SettleHour(
            period.AccountId,
            period.NodeId,
            period.PeriodStart,
            inputs.Trades,
            inputs.DaPrice,
            inputs.RtPrice,
            inputs.MeterIntervals,
            runVersion: prior.Statement.RunVersion + 1,
            rtIntervalPrices: inputs.RtIntervalPrices);
        var delta = SettlementEngine.CalculateRestatementDelta(prior.Statement, statement);

        var already = period.Statements.FirstOrDefault(s => s.SourceFileId == sourceFileId);
        if (already is not null)
        {
            return Received(already, sourceFileId, meterIntervals);
        }

        // The database keeps microseconds. Rounding here means the answer to a repeat, read back from the database,
        // is identical to the answer given the first time.
        var recordedAt = new DateTimeOffset(clock.GetUtcNow().Ticks / 10 * 10, TimeSpan.Zero);
        var stored = new StoredStatement(statement, sourceFileId, delta, inputs, recordedAt);
        try
        {
            await store.AddStatementAsync(deliveryPeriodId, stored, cancellationToken);
            return new RevisionResult(stored, Created: true);
        }
        catch (DuplicateSourceFileException)
        {
            // The same file arrived twice at once and the other request stored it first. Answer as if we had seen it earlier.
            var latest = await store.FindAsync(deliveryPeriodId, cancellationToken)
                ?? throw new DeliveryPeriodNotFoundException($"No delivery period {deliveryPeriodId}");
            var existing = latest.Statements.FirstOrDefault(s => s.SourceFileId == sourceFileId)
                ?? throw new SourceFileConflictException("Another correction was applied to this period at the same moment. Send the file again.");
            return Received(existing, sourceFileId, meterIntervals);
        }
    }

    private static RevisionResult Received(StoredStatement existing, string sourceFileId, IReadOnlyList<MeterInterval> meterIntervals) =>
        SameReadings(existing.Inputs.MeterIntervals, meterIntervals)
            ? new RevisionResult(existing, Created: false)
            : throw new SourceFileConflictException($"Source file {sourceFileId} was already received with different readings");

    /// <summary>Readings are the same if every interval start has the same value, whatever the order or the formatting.</summary>
    private static bool SameReadings(IReadOnlyList<MeterInterval> stored, IReadOnlyList<MeterInterval> received)
    {
        if (stored.Count != received.Count)
        {
            return false;
        }

        return stored.OrderBy(m => m.IntervalStart.UtcDateTime)
            .Zip(received.OrderBy(m => m.IntervalStart.UtcDateTime), (a, b) => a.IntervalStart == b.IntervalStart && a.ActualMwh == b.ActualMwh)
            .All(same => same);
    }

    public Task ResetAllAsync(CancellationToken cancellationToken) => store.ResetAllAsync(cancellationToken);

    public Task<IReadOnlyList<StoredPeriodSummary>> ListRecentAsync(CancellationToken cancellationToken) =>
        store.ListRecentAsync(limit: 100, cancellationToken);

    public Task<StoredPeriod?> GetAsync(Guid deliveryPeriodId, CancellationToken cancellationToken) =>
        store.FindAsync(deliveryPeriodId, cancellationToken);
}
