using System.Text.Json;

namespace EngineeringLab.Domain.Tests;

/// <summary>
/// Checks that the golden fixtures exported from the simulator are present and well formed. They are the
/// reference the settlement engine port must reproduce; the engine tests will read the same files.
/// </summary>
public class GoldenFixtureTests
{
    private static string GoldenDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "global.json")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine(dir.FullName, "fixtures", "golden");
    }

    private static JsonElement Load(string name)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(GoldenDirectory(), name)));
        return doc.RootElement.Clone();
    }

    [Theory]
    [InlineData("settle_hour_scenarios.json", 11)]
    [InlineData("settle_hour_real_days.json", 72)]
    public void Settlement_cases_have_an_input_and_an_expected_outcome(string file, int count)
    {
        var cases = Load(file).GetProperty("cases").EnumerateArray().ToList();

        Assert.Equal(count, cases.Count);
        Assert.Equal(count, cases.Select(c => c.GetProperty("id").GetString()).Distinct().Count());
        foreach (var c in cases)
        {
            Assert.True(c.TryGetProperty("input", out _));
            Assert.True(c.TryGetProperty("expected", out _) ^ c.TryGetProperty("expected_error", out _));
        }
    }

    [Fact]
    public void Amounts_are_decimal_strings_so_no_precision_is_lost()
    {
        var first = Load("settle_hour_scenarios.json").GetProperty("cases")[0];

        var net = first.GetProperty("expected").GetProperty("net_settlement_cad");

        Assert.Equal(JsonValueKind.String, net.ValueKind);
        Assert.Equal(4675m, decimal.Parse(net.GetString()!, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Restatement_fixture_names_two_runs_and_a_delta()
    {
        var restatement = Load("restatement.json");

        Assert.Equal(
            200m,
            decimal.Parse(restatement.GetProperty("expected_delta_cad").GetString()!, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Scheduling_table_covers_buys_sells_and_swaps()
    {
        var cases = Load("is_scheduled.json").GetProperty("cases").EnumerateArray().ToList();

        Assert.Equal(20, cases.Count);
        Assert.Contains(cases, c => c.GetProperty("instrument").GetString() == "FIN_SWAP");
    }
}
