using System.Globalization;
using System.Text.Json;
using EngineeringLab.Domain.Settlement;

namespace EngineeringLab.Domain.Tests;

/// <summary>Reads the golden fixtures and turns their JSON into domain types. Parsing lives here, not in the Domain project.</summary>
internal static class Golden
{
    public static string Directory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "global.json")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine(dir.FullName, "fixtures", "golden");
    }

    public static JsonElement Load(string name)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Directory(), name)));
        return doc.RootElement.Clone();
    }

    public static JsonElement Case(string file, string id) =>
        Load(file).GetProperty("cases").EnumerateArray().Single(c => c.GetProperty("id").GetString() == id);

    public static IEnumerable<object[]> CaseIds(string file) =>
        Load(file).GetProperty("cases").EnumerateArray().Select(c => new object[] { c.GetProperty("id").GetString()! });

    public static decimal Dec(JsonElement e) => decimal.Parse(e.GetString()!, NumberStyles.Float, CultureInfo.InvariantCulture);

    public static DateTimeOffset Time(JsonElement e) => DateTimeOffset.Parse(e.GetString()!, CultureInfo.InvariantCulture);

    public static LmpPrice Price(JsonElement e) =>
        new(Dec(e.GetProperty("energy_comp")), Dec(e.GetProperty("congestion_comp")), Dec(e.GetProperty("loss_comp")));

    public static Trade Trade(JsonElement e) =>
        new(
            e.GetProperty("trade_id").GetString()!,
            Instrument(e.GetProperty("instrument").GetString()!),
            Side(e.GetProperty("side").GetString()!),
            Dec(e.GetProperty("volume_mwh")),
            Dec(e.GetProperty("contract_price")));

    public static InstrumentType Instrument(string s) => s switch
    {
        "DA_PHYSICAL" => InstrumentType.DaPhysical,
        "FIN_SWAP" => InstrumentType.FinSwap,
        _ => throw new ArgumentOutOfRangeException(nameof(s), s, "Unknown instrument"),
    };

    public static TradeSide Side(string s) => s switch
    {
        "BUY" => TradeSide.Buy,
        "SELL" => TradeSide.Sell,
        _ => throw new ArgumentOutOfRangeException(nameof(s), s, "Unknown side"),
    };

    /// <summary>The result of running the engine on a fixture case's input, or the error it raised.</summary>
    public static (HourlySettlementStatement? Statement, InvalidSettlementInputException? Error, List<string> ScheduledIds) Run(JsonElement input)
    {
        var da = Price(input.GetProperty("da_price"));
        var all = input.GetProperty("trades").EnumerateArray().Select(Trade).ToList();
        var trades = input.GetProperty("apply_scheduling").GetBoolean() ? all.Where(t => SettlementEngine.IsScheduled(t, da)).ToList() : all;
        var scheduledIds = trades.Select(t => t.TradeId).ToList();
        var slots = input.GetProperty("rt_interval_prices");
        IReadOnlyList<decimal>? rtSlots = slots.ValueKind == JsonValueKind.Null ? null : slots.EnumerateArray().Select(Dec).ToList();
        var meter = input.GetProperty("meter_intervals").EnumerateArray()
            .Select(m => new MeterInterval(Time(m.GetProperty("interval_start")), Dec(m.GetProperty("actual_mwh")))).ToList();
        try
        {
            var statement = SettlementEngine.SettleHour(
                input.GetProperty("account_id").GetString()!,
                input.GetProperty("node_id").GetString()!,
                Time(input.GetProperty("delivery_hour")),
                trades,
                da,
                Price(input.GetProperty("rt_price")),
                meter,
                input.GetProperty("run_version").GetInt32(),
                rtSlots);
            return (statement, null, scheduledIds);
        }
        catch (InvalidSettlementInputException e)
        {
            return (null, e, scheduledIds);
        }
    }
}
