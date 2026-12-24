using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EngineeringLab.Lesson08.Tests;

/// <summary>
/// Lesson 8, late meter data. The hour is 14:00 UTC on 15 July 2026: 100 MWh bought day-ahead at 40, real-time price 50.
/// Metered at 100 MWh the account owes 4,000. A corrected file says 104 MWh, so it owes 4,200: an adjustment of +200.
/// Every test goes through the API only, so any correct design passes.
/// </summary>
[Collection("api")]
public class LateMeterDataTests(LessonApi api)
{
    private async Task<Guid> SettleHour()
    {
        var created = await api.Client.PostAsJsonAsync("/settlement-runs", SampleHour.Request(SampleHour.NewAccount()));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await Json(created)).GetProperty("settlementHourId").GetGuid();
    }

    private Task<HttpResponseMessage> SendFile(Guid hourId, string fileId, decimal metered = 104m, int readings = 12) =>
        api.Client.PostAsJsonAsync($"/settlement-runs/{hourId}/revisions", SampleHour.Revision(fileId, metered, readings));

    private async Task<JsonElement> Runs(Guid hourId) =>
        (await Json(await api.Client.GetAsync($"/settlement-runs/{hourId}"))).GetProperty("runs");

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
        Assert.Equal(1, run.GetProperty("runVersion").GetInt32());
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
        Assert.Equal(2, run.GetProperty("runVersion").GetInt32());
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
        Assert.Equal(2, again.GetProperty("runVersion").GetInt32());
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
}
