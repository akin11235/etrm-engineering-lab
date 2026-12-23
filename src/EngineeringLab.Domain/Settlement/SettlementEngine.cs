using System.Globalization;

namespace EngineeringLab.Domain.Settlement;

/// <summary>
/// Two-settlement clearing for one hour:
/// 1. The day-ahead physical position settles at the day-ahead price.
/// 2. The real-time deviation (metered minus day-ahead scheduled) settles at the real-time price.
/// 3. Financial swaps settle against the real-time price and a fixed strike.
/// Money is <see cref="decimal"/>, rounded half away from zero to four places. Each charge is rounded, then the net.
/// </summary>
public static class SettlementEngine
{
    private const int Places = 4;
    private const int IntervalsPerHour = 12;

    /// <summary>
    /// Did this trade clear the day-ahead auction? The limit is compared with the energy component, not the total price:
    /// a day-ahead buy clears if its limit is at or above it, a sell if its limit is at or below it. Swaps are financial
    /// and always count as scheduled.
    /// </summary>
    public static bool IsScheduled(Trade trade, LmpPrice daPrice)
    {
        ArgumentNullException.ThrowIfNull(trade);
        ArgumentNullException.ThrowIfNull(daPrice);

        if (trade.Instrument != InstrumentType.DaPhysical)
        {
            return true;
        }

        return trade.Side == TradeSide.Buy
            ? trade.ContractPrice >= daPrice.EnergyComp
            : trade.ContractPrice <= daPrice.EnergyComp;
    }

    /// <summary>
    /// Settles one hour. With twelve five-minute real-time prices the imbalance is priced slot by slot, and the swap settles
    /// on their average. Without them, one hourly real-time price applies to the whole imbalance.
    /// </summary>
    public static HourlySettlementStatement SettleHour(
        string accountId,
        string nodeId,
        DateTimeOffset deliveryHour,
        IReadOnlyList<Trade> trades,
        LmpPrice daPrice,
        LmpPrice rtPrice,
        IReadOnlyList<MeterInterval> meterIntervals,
        int runVersion = 1,
        IReadOnlyList<decimal>? rtIntervalPrices = null)
    {
        ArgumentNullException.ThrowIfNull(trades);
        ArgumentNullException.ThrowIfNull(daPrice);
        ArgumentNullException.ThrowIfNull(rtPrice);
        ArgumentNullException.ThrowIfNull(meterIntervals);

        if (meterIntervals.Count != IntervalsPerHour)
        {
            throw new InvalidSettlementInputException(
                $"Incomplete metering data: expected {IntervalsPerHour} five-minute intervals, got {meterIntervals.Count}");
        }

        var daScheduledMwh = trades.Where(t => t.Instrument == InstrumentType.DaPhysical).Sum(t => t.SignedVolumeMwh);
        var rtActualMwh = Round(meterIntervals.Sum(m => m.ActualMwh));
        var imbalanceMwh = Round(rtActualMwh - daScheduledMwh);

        var daLmp = Round(daPrice.TotalLmp);
        var daChargeCad = Round(daScheduledMwh * daLmp);

        decimal rtLmp;
        decimal rtForSwap;
        decimal imbalanceChargeCad;
        if (rtIntervalPrices is null)
        {
            rtLmp = Round(rtPrice.TotalLmp);
            rtForSwap = rtLmp;
            imbalanceChargeCad = Round(imbalanceMwh * rtLmp);
        }
        else
        {
            if (rtIntervalPrices.Count != IntervalsPerHour)
            {
                throw new InvalidSettlementInputException(
                    $"Expected {IntervalsPerHour} five-minute RT prices, got {rtIntervalPrices.Count}");
            }

            rtForSwap = rtIntervalPrices.Sum() / IntervalsPerHour;
            rtLmp = Round(rtForSwap);
            var scheduledPerInterval = daScheduledMwh / IntervalsPerHour;
            imbalanceChargeCad = Round(
                meterIntervals.OrderBy(m => m.IntervalStart)
                    .Zip(rtIntervalPrices, (m, price) => (m.ActualMwh - scheduledPerInterval) * price)
                    .Sum());
        }

        // A bought swap struck at 45 against a real-time price of 90 pays 45 per MWh, which reduces what is owed.
        var swapPnlCad = Round(
            trades.Where(t => t.Instrument == InstrumentType.FinSwap).Sum(t => t.SignedVolumeMwh * (rtForSwap - t.ContractPrice)));

        var netSettlementCad = Round(daChargeCad + imbalanceChargeCad - swapPnlCad);

        return new HourlySettlementStatement(
            IdempotencyKey: string.Create(
                CultureInfo.InvariantCulture,
                $"{accountId}:{nodeId}:{deliveryHour.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture)}:v{runVersion}"),
            RunVersion: runVersion,
            DaScheduledMwh: Round(daScheduledMwh),
            RtActualMwh: rtActualMwh,
            ImbalanceMwh: imbalanceMwh,
            DaLmp: daLmp,
            RtLmp: rtLmp,
            RtIntervalPrices: rtIntervalPrices,
            DaChargeCad: daChargeCad,
            ImbalanceChargeCad: imbalanceChargeCad,
            FinSwapPnlCad: swapPnlCad,
            NetSettlementCad: netSettlementCad);
    }

    /// <summary>The invoice adjustment when a revised run replaces an earlier one: the difference in net settlement.</summary>
    public static decimal CalculateRestatementDelta(HourlySettlementStatement prior, HourlySettlementStatement revised)
    {
        ArgumentNullException.ThrowIfNull(prior);
        ArgumentNullException.ThrowIfNull(revised);

        if (revised.RunVersion <= prior.RunVersion)
        {
            throw new InvalidSettlementInputException("Revised statement must have a higher run_version than prior statement");
        }

        return Round(revised.NetSettlementCad - prior.NetSettlementCad);
    }

    private static decimal Round(decimal value) => Math.Round(value, Places, MidpointRounding.AwayFromZero);
}
