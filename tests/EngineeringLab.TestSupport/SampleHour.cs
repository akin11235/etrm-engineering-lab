using System.Globalization;

namespace EngineeringLab.TestSupport;

/// <summary>
/// The worked example from the lesson card: 100 MWh bought day-ahead at 40, real-time price 50, for 14:00 UTC on 15 July 2026.
/// Metered at 100 MWh the net settlement is 4,000. Each test uses its own account, so tests can share one database.
/// </summary>
public static class SampleHour
{
    public static string NewAccount() => $"ACCT-{Guid.NewGuid():N}";

    /// <summary>A request to settle the hour, with the meter total spread evenly over 12 five-minute readings.</summary>
    public static object Request(string accountId, decimal meteredMwh = 100m, int readings = 12) => new
    {
        accountId,
        nodeId = "TORONTO-ZONE",
        periodStart = "2026-07-15T14:00:00Z",
        periodEnd = "2026-07-15T15:00:00Z",
        trades = new[]
        {
            new { tradeId = "T-1", instrument = "DaPhysical", side = "Buy", volumeMwh = "100", contractPrice = "40" },
        },
        daPrice = new { energyComp = "40", congestionComp = "0", lossComp = "0" },
        rtPrice = new { energyComp = "50", congestionComp = "0", lossComp = "0" },
        meterIntervals = MeterIntervals(meteredMwh, readings),
    };

    /// <summary>A corrected meter file for the hour.</summary>
    public static object Revision(string sourceFileId, decimal meteredMwh = 104m, int readings = 12) => new
    {
        sourceFileId,
        meterIntervals = MeterIntervals(meteredMwh, readings),
    };

    public static object[] MeterIntervals(decimal meteredMwh, int readings = 12)
    {
        var each = (meteredMwh / 12).ToString(CultureInfo.InvariantCulture);
        return [.. Enumerable.Range(0, readings).Select(i => (object)new
        {
            intervalStart = new DateTimeOffset(2026, 7, 15, 14, 0, 0, TimeSpan.Zero).AddMinutes(5 * i).ToString("O", CultureInfo.InvariantCulture),
            actualMwh = each,
        })];
    }
}
