using EngineeringLab.Domain.Settlement;

namespace EngineeringLab.Application.Settlement;

public sealed class SettlementRunService(ISettlementRunStore store, TimeProvider clock)
{
    /// <summary>Settles an hour for the first time and stores it as run 1.</summary>
    public async Task<StoredHour> SettleHourAsync(SettleHourCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.AccountId) || string.IsNullOrWhiteSpace(command.NodeId))
        {
            throw new InvalidSettlementInputException("An account id and a node id are required");
        }

        var deliveryHour = command.DeliveryHour.ToUniversalTime();
        if (deliveryHour.Ticks % TimeSpan.TicksPerHour != 0)
        {
            throw new InvalidSettlementInputException("The delivery hour must start on the hour");
        }

        var statement = SettlementEngine.SettleHour(
            command.AccountId,
            command.NodeId,
            deliveryHour,
            command.Trades,
            command.DaPrice,
            command.RtPrice,
            command.MeterIntervals,
            runVersion: 1,
            rtIntervalPrices: command.RtIntervalPrices);

        var inputs = new InputsSnapshot(command.Trades, command.DaPrice, command.RtPrice, command.MeterIntervals, command.RtIntervalPrices);
        var run = new StoredRun(statement, SourceFileId: null, RestatementDeltaCad: null, inputs, clock.GetUtcNow());

        return await store.AddHourWithFirstRunAsync(command.AccountId, command.NodeId, deliveryHour, run, cancellationToken);
    }

    /// <summary>
    /// A corrected meter file arrives for an hour that was already settled. Settles the hour again with the new readings,
    /// as the next run, and records the difference from the run before it. A file already received is not applied twice:
    /// the run it produced is returned. The same file id with different readings is refused.
    /// </summary>
    public async Task<RevisionResult> ReviseHourAsync(
        Guid settlementHourId,
        string sourceFileId,
        IReadOnlyList<MeterInterval> meterIntervals,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(meterIntervals);

        if (string.IsNullOrWhiteSpace(sourceFileId))
        {
            throw new InvalidSettlementInputException("A source file id is required");
        }

        var hour = await store.FindAsync(settlementHourId, cancellationToken)
            ?? throw new SettlementHourNotFoundException($"No settlement hour {settlementHourId}");

        var prior = hour.Runs[^1];
        var inputs = prior.Inputs with { MeterIntervals = meterIntervals };
        var statement = SettlementEngine.SettleHour(
            hour.AccountId,
            hour.NodeId,
            hour.DeliveryHour,
            inputs.Trades,
            inputs.DaPrice,
            inputs.RtPrice,
            inputs.MeterIntervals,
            runVersion: prior.Statement.RunVersion + 1,
            rtIntervalPrices: inputs.RtIntervalPrices);
        var delta = SettlementEngine.CalculateRestatementDelta(prior.Statement, statement);

        var already = hour.Runs.FirstOrDefault(r => r.SourceFileId == sourceFileId);
        if (already is not null)
        {
            return Received(already, sourceFileId, meterIntervals);
        }

        // The database keeps microseconds. Rounding here means the answer to a repeat, read back from the database,
        // is identical to the answer given the first time.
        var recordedAt = new DateTimeOffset(clock.GetUtcNow().Ticks / 10 * 10, TimeSpan.Zero);
        var run = new StoredRun(statement, sourceFileId, delta, inputs, recordedAt);
        try
        {
            await store.AddRunAsync(settlementHourId, run, cancellationToken);
            return new RevisionResult(run, Created: true);
        }
        catch (DuplicateSourceFileException)
        {
            // The same file arrived twice at once and the other request stored it first. Answer as if we had seen it earlier.
            var latest = await store.FindAsync(settlementHourId, cancellationToken)
                ?? throw new SettlementHourNotFoundException($"No settlement hour {settlementHourId}");
            var stored = latest.Runs.FirstOrDefault(r => r.SourceFileId == sourceFileId)
                ?? throw new SourceFileConflictException("Another correction was applied to this hour at the same moment. Send the file again.");
            return Received(stored, sourceFileId, meterIntervals);
        }
    }

    private static RevisionResult Received(StoredRun existing, string sourceFileId, IReadOnlyList<MeterInterval> meterIntervals) =>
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

    public Task<IReadOnlyList<StoredHourSummary>> ListRecentAsync(CancellationToken cancellationToken) =>
        store.ListRecentAsync(limit: 100, cancellationToken);

    public Task<StoredHour?> GetAsync(Guid settlementHourId, CancellationToken cancellationToken) =>
        store.FindAsync(settlementHourId, cancellationToken);
}
