using EngineeringLab.Domain.Settlement;

namespace EngineeringLab.Domain.Tests;

/// <summary>
/// The settlement engine must reproduce every case in the golden fixtures exactly: the same statement, or the same refusal.
/// Each case is its own test, named by its fixture id, so a failure says which business situation is wrong.
/// </summary>
public class SettlementGoldenTests
{
    public static IEnumerable<object[]> ScenarioCases() => Golden.CaseIds("settle_hour_scenarios.json");

    public static IEnumerable<object[]> RealDayCases() => Golden.CaseIds("settle_hour_real_days.json");

    [Theory]
    [MemberData(nameof(ScenarioCases))]
    public void Scenario_case_reproduces_the_golden_result(string caseId) =>
        AssertReproduces(Golden.Case("settle_hour_scenarios.json", caseId));

    [Theory]
    [MemberData(nameof(RealDayCases))]
    public void Real_day_hour_reproduces_the_golden_result(string caseId) =>
        AssertReproduces(Golden.Case("settle_hour_real_days.json", caseId));

    [Fact]
    public void A_revised_run_changes_net_settlement_by_the_restatement_delta()
    {
        var fixture = Golden.Load("restatement.json");
        var prior = Settle(fixture.GetProperty("prior_case").GetString()!);
        var revised = Settle(fixture.GetProperty("revised_case").GetString()!);

        var delta = SettlementEngine.CalculateRestatementDelta(prior, revised);

        Assert.Equal(Golden.Dec(fixture.GetProperty("expected_delta_cad")), delta);
    }

    [Fact]
    public void A_revised_run_whose_version_is_not_higher_is_refused()
    {
        var fixture = Golden.Load("restatement.json");
        var prior = Settle(fixture.GetProperty("prior_case").GetString()!);
        var revised = Settle(fixture.GetProperty("revised_case").GetString()!);

        Assert.Throws<InvalidSettlementInputException>(() => SettlementEngine.CalculateRestatementDelta(revised, prior));
        Assert.Throws<InvalidSettlementInputException>(() => SettlementEngine.CalculateRestatementDelta(prior, prior));
    }

    [Fact]
    public void Every_row_of_the_clearing_table_matches()
    {
        var rows = Golden.Load("is_scheduled.json").GetProperty("cases").EnumerateArray().ToList();
        Assert.Equal(20, rows.Count);
        foreach (var c in rows)
        {
            var trade = new Trade("T", Golden.Instrument(c.GetProperty("instrument").GetString()!), Golden.Side(c.GetProperty("side").GetString()!), 1m, Golden.Dec(c.GetProperty("limit")));
            var energy = Golden.Dec(c.GetProperty("da_energy"));
            var da = new LmpPrice(energy, Golden.Dec(c.GetProperty("da_total_lmp")) - energy, 0m);

            Assert.Equal(c.GetProperty("expected").GetBoolean(), SettlementEngine.IsScheduled(trade, da));
        }
    }

    private static HourlySettlementStatement Settle(string caseId)
    {
        var (statement, error, _) = Golden.Run(Golden.Case("settle_hour_scenarios.json", caseId).GetProperty("input"));
        Assert.Null(error);
        return statement!;
    }

    private static void AssertReproduces(System.Text.Json.JsonElement fixtureCase)
    {
        var (statement, error, scheduledIds) = Golden.Run(fixtureCase.GetProperty("input"));

        if (fixtureCase.TryGetProperty("expected_scheduled_trade_ids", out var ids))
        {
            Assert.Equal(ids.EnumerateArray().Select(i => i.GetString()!), scheduledIds);
        }

        if (fixtureCase.TryGetProperty("expected_error", out var expectedError))
        {
            Assert.NotNull(error);
            Assert.Equal(expectedError.GetProperty("message").GetString(), error.Message);
            return;
        }

        Assert.Null(error);
        var e = fixtureCase.GetProperty("expected");
        Assert.NotNull(statement);
        Assert.Equal(e.GetProperty("idempotency_key").GetString(), statement.IdempotencyKey);
        Assert.Equal(e.GetProperty("run_version").GetInt32(), statement.RunVersion);
        Assert.Equal(Golden.Dec(e.GetProperty("da_scheduled_mwh")), statement.DaScheduledMwh);
        Assert.Equal(Golden.Dec(e.GetProperty("rt_actual_mwh")), statement.RtActualMwh);
        Assert.Equal(Golden.Dec(e.GetProperty("imbalance_mwh")), statement.ImbalanceMwh);
        Assert.Equal(Golden.Dec(e.GetProperty("da_lmp")), statement.DaLmp);
        Assert.Equal(Golden.Dec(e.GetProperty("rt_lmp")), statement.RtLmp);
        Assert.Equal(Golden.Dec(e.GetProperty("da_charge_cad")), statement.DaChargeCad);
        Assert.Equal(Golden.Dec(e.GetProperty("imbalance_charge_cad")), statement.ImbalanceChargeCad);
        Assert.Equal(Golden.Dec(e.GetProperty("fin_swap_pnl_cad")), statement.FinSwapPnlCad);
        Assert.Equal(Golden.Dec(e.GetProperty("net_settlement_cad")), statement.NetSettlementCad);

        var slots = e.GetProperty("rt_interval_prices");
        if (slots.ValueKind == System.Text.Json.JsonValueKind.Null)
        {
            Assert.Null(statement.RtIntervalPrices);
        }
        else
        {
            Assert.Equal(slots.EnumerateArray().Select(Golden.Dec), statement.RtIntervalPrices);
        }
    }
}
