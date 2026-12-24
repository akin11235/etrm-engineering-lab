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
    /// as the next run, and records the difference from the run before it.
    /// </summary>
    public async Task<StoredRun> ReviseHourAsync(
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

        var run = new StoredRun(statement, sourceFileId, delta, inputs, clock.GetUtcNow());
        await store.AddRunAsync(settlementHourId, run, cancellationToken);
        return run;
    }

    public Task ResetAllAsync(CancellationToken cancellationToken) => store.ResetAllAsync(cancellationToken);

    public Task<IReadOnlyList<StoredHourSummary>> ListRecentAsync(CancellationToken cancellationToken) =>
        store.ListRecentAsync(limit: 100, cancellationToken);

    public Task<StoredHour?> GetAsync(Guid settlementHourId, CancellationToken cancellationToken) =>
        store.FindAsync(settlementHourId, cancellationToken);
}
