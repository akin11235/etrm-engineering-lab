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

    public Task<IReadOnlyList<StoredHourSummary>> ListRecentAsync(CancellationToken cancellationToken) =>
        store.ListRecentAsync(limit: 100, cancellationToken);

    public Task<StoredHour?> GetAsync(Guid settlementHourId, CancellationToken cancellationToken) =>
        store.FindAsync(settlementHourId, cancellationToken);
}
