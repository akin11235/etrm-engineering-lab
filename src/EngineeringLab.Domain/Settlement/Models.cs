using System.Text.Json.Serialization;

namespace EngineeringLab.Domain.Settlement;

public enum TradeSide
{
    Buy,
    Sell,
}

public enum InstrumentType
{
    /// <summary>Physical energy bought or sold in the day-ahead auction.</summary>
    DaPhysical,

    /// <summary>A financial swap: settled against the real-time price, never scheduled.</summary>
    FinSwap,
}

/// <summary>A trade for one delivery hour. Volume is always positive; direction comes from <see cref="Side"/>.</summary>
public sealed record Trade(string TradeId, InstrumentType Instrument, TradeSide Side, decimal VolumeMwh, decimal ContractPrice)
{
    /// <summary>Positive for a buyer (load), negative for a seller (generator).</summary>
    [JsonIgnore]
    public decimal SignedVolumeMwh => Side == TradeSide.Buy ? VolumeMwh : -VolumeMwh;
}

/// <summary>A locational marginal price: energy plus congestion plus losses, in CAD per MWh.</summary>
public sealed record LmpPrice(decimal EnergyComp, decimal CongestionComp, decimal LossComp)
{
    [JsonIgnore]
    public decimal TotalLmp => EnergyComp + CongestionComp + LossComp;
}

/// <summary>One five-minute revenue meter reading. Positive is energy drawn from the grid.</summary>
public sealed record MeterInterval(DateTimeOffset IntervalStart, decimal ActualMwh);

/// <summary>
/// What is owed for one account, node and delivery hour. Positive amounts are what the account owes.
/// All money and volume figures are rounded to four decimal places.
/// </summary>
public sealed record HourlySettlementStatement(
    string IdempotencyKey,
    int RunVersion,
    decimal DaScheduledMwh,
    decimal RtActualMwh,
    decimal ImbalanceMwh,
    decimal DaLmp,
    decimal RtLmp,
    IReadOnlyList<decimal>? RtIntervalPrices,
    decimal DaChargeCad,
    decimal ImbalanceChargeCad,
    decimal FinSwapPnlCad,
    decimal NetSettlementCad);

/// <summary>The inputs to a settlement are not usable (for example, a missing meter reading).</summary>
public sealed class InvalidSettlementInputException(string message) : Exception(message);
