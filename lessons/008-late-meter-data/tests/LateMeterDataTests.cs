using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EngineeringLab.Lesson08.Tests;

/// <summary>
/// Lesson 8, revised meter data after settlement. The hour is 14:00 UTC on 15 July 2026: 100 MWh bought day-ahead at 40, real-time price 50.
/// Metered at 100 MWh the account owes 4,000. A corrected file says 104 MWh, so it owes 4,200: an adjustment of +200.
/// Every test goes through the API only, so any correct design passes.
/// </summary>
[Collection("api")]
public class LateMeterDataTests(LessonApi api)
{
    private async Task<Guid> SettleHour()
    {
        var created = await api.Client.PostAsJsonAsync("/settlement-statements", SampleHour.Request(SampleHour.NewAccount()));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await Json(created)).GetProperty("deliveryPeriodId").GetGuid();
    }

    private Task<HttpResponseMessage> SendFile(Guid hourId, string fileId, decimal metered = 104m, int readings = 12) =>
        api.Client.PostAsJsonAsync($"/settlement-statements/{hourId}/revisions", SampleHour.Revision(fileId, metered, readings));

    private async Task<JsonElement> Runs(Guid hourId) =>
        (await Json(await api.Client.GetAsync($"/settlement-statements/{hourId}"))).GetProperty("statements");

    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.Clone();
    }

    // 1 to 6: what already worked before the lesson. They must still pass.

    [Fact]
    [Trait("Check", "1")]
    public async Task Settling_an_hour_stores_run_1_with_a_net_settlement_of_4000()
    {
        var hourId = await SettleHour();

        var run = Assert.Single((await Runs(hourId)).EnumerateArray());
        Assert.Equal(1, run.GetProperty("statementVersion").GetInt32());
        Assert.Equal("4000.0000", run.GetProperty("netSettlementCad").GetString());
    }

    [Fact]
    [Trait("Check", "2")]
    public async Task A_corrected_file_creates_run_2_with_a_net_settlement_of_4200_and_a_restatement_delta_of_plus_200()
    {
        var hourId = await SettleHour();

        var response = await SendFile(hourId, "FILE-A");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var run = await Json(response);
        Assert.Equal(2, run.GetProperty("statementVersion").GetInt32());
        Assert.Equal("4200.0000", run.GetProperty("netSettlementCad").GetString());
        Assert.Equal("200.0000", run.GetProperty("restatementDeltaCad").GetString());
    }

    [Fact]
    [Trait("Check", "3")]
    public async Task Run_1_is_unchanged_after_the_corrected_file_is_applied()
    {
        var hourId = await SettleHour();
        var before = (await Runs(hourId))[0].GetRawText();

        await SendFile(hourId, "FILE-A");

        Assert.Equal(before, (await Runs(hourId))[0].GetRawText());
    }

    [Fact]
    [Trait("Check", "4")]
    public async Task Each_run_keeps_the_readings_it_used()
    {
        var hourId = await SettleHour();
        await SendFile(hourId, "FILE-A");

        var runs = await Runs(hourId);

        Assert.Equal("100.0000", runs[0].GetProperty("rtActualMwh").GetString());
        Assert.Equal("104.0000", runs[1].GetProperty("rtActualMwh").GetString());
        Assert.Equal(12, runs[0].GetProperty("meterIntervals").GetArrayLength());
        Assert.Equal(12, runs[1].GetProperty("meterIntervals").GetArrayLength());
    }

    [Fact]
    [Trait("Check", "5")]
    public async Task A_corrected_file_with_11_readings_is_refused_and_nothing_is_stored()
    {
        var hourId = await SettleHour();

        var response = await SendFile(hourId, "FILE-A", readings: 11);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Single((await Runs(hourId)).EnumerateArray());
    }

    [Fact]
    [Trait("Check", "6")]
    public async Task A_corrected_file_for_an_unknown_hour_is_refused()
    {
        var response = await SendFile(Guid.NewGuid(), "FILE-A");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // 7 to 9: what the lesson asks for.

    [Fact]
    [Trait("Check", "7")]
    public async Task The_same_corrected_file_sent_twice_leaves_exactly_two_runs()
    {
        var hourId = await SettleHour();

        await SendFile(hourId, "FILE-A");
        await SendFile(hourId, "FILE-A");

        Assert.Equal(2, (await Runs(hourId)).GetArrayLength());
    }

    [Fact]
    [Trait("Check", "8")]
    public async Task The_repeat_returns_the_original_run_2_and_its_delta_not_a_new_run()
    {
        var hourId = await SettleHour();
        var first = await Json(await SendFile(hourId, "FILE-A"));

        var repeat = await SendFile(hourId, "FILE-A");

        Assert.Equal(HttpStatusCode.OK, repeat.StatusCode);
        var again = await Json(repeat);
        Assert.Equal(2, again.GetProperty("statementVersion").GetInt32());
        Assert.Equal("200.0000", again.GetProperty("restatementDeltaCad").GetString());
        Assert.Equal(first.GetProperty("recordedAt").GetString(), again.GetProperty("recordedAt").GetString());
    }

    [Fact]
    [Trait("Check", "9")]
    public async Task The_same_file_id_with_different_readings_is_refused_and_changes_nothing()
    {
        var hourId = await SettleHour();
        await SendFile(hourId, "FILE-A", metered: 104m);

        var response = await SendFile(hourId, "FILE-A", metered: 110m);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var runs = await Runs(hourId);
        Assert.Equal(2, runs.GetArrayLength());
        Assert.Equal("4200.0000", runs[1].GetProperty("netSettlementCad").GetString());
    }

    [Fact]
    [Trait("Check", "10")]
    public async Task The_same_file_with_its_readings_in_a_different_order_is_a_repeat()
    {
        var hourId = await SettleHour();
        var first = await Json(await SendFile(hourId, "FILE-A"));

        var reordered = new
        {
            sourceFileId = "FILE-A",
            meterIntervals = SampleHour.MeterIntervals(104m).Reverse().ToArray(),
        };
        var repeat = await api.Client.PostAsJsonAsync($"/settlement-statements/{hourId}/revisions", reordered);

        Assert.Equal(HttpStatusCode.OK, repeat.StatusCode);
        Assert.Equal(first.GetProperty("recordedAt").GetString(), (await Json(repeat)).GetProperty("recordedAt").GetString());
        Assert.Equal(2, (await Runs(hourId)).GetArrayLength());
    }

    /// <summary>
    /// Twenty copies of one file arrive at the same moment, five times over. A failing result proves the code is unsafe;
    /// a passing result is strong evidence, not proof, because a race can get lucky.
    /// </summary>
    [Fact]
    [Trait("Check", "11")]
    public async Task Twenty_copies_of_one_file_sent_at_the_same_moment_make_exactly_one_run()
    {
        for (var round = 1; round <= 5; round++)
        {
            var hourId = await SettleHour();
            var start = new TaskCompletionSource();
            var sends = Enumerable.Range(0, 20).Select(async _ =>
            {
                await start.Task;
                return (await SendFile(hourId, $"BURST-{round}")).StatusCode;
            }).ToList();
            start.SetResult();
            var statuses = await Task.WhenAll(sends);

            Assert.All(statuses, s => Assert.True(s is HttpStatusCode.Created or HttpStatusCode.OK, $"round {round}: got {(int)s}"));
            Assert.Equal(1, statuses.Count(s => s == HttpStatusCode.Created));
            Assert.Equal(2, (await Runs(hourId)).GetArrayLength());
        }
    }
}
