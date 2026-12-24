using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace EngineeringLab.Api.Tests;

[Collection("api")]
public class ReviseHourTests(ApiFixture api)
{
    private async Task<(Guid HourId, string Account)> SettledHour()
    {
        var account = SampleHour.NewAccount();
        var created = await api.Client.PostAsJsonAsync("/settlement-runs", SampleHour.Request(account));
        using var body = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        return (body.RootElement.GetProperty("settlementHourId").GetGuid(), account);
    }

    private Task<HttpResponseMessage> Revise(Guid hourId, string fileId, decimal metered = 104m, int readings = 12) =>
        api.Client.PostAsJsonAsync($"/settlement-runs/{hourId}/revisions", SampleHour.Revision(fileId, metered, readings));

    private async Task<JsonElement> Runs(Guid hourId)
    {
        using var doc = JsonDocument.Parse(await api.Client.GetStringAsync($"/settlement-runs/{hourId}"));
        return doc.RootElement.GetProperty("runs").Clone();
    }

    [Fact]
    public async Task A_corrected_file_creates_run_2_with_a_net_settlement_of_4200_and_a_delta_of_plus_200()
    {
        var (hourId, _) = await SettledHour();

        var response = await Revise(hourId, "FILE-A");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var run = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(2, run.RootElement.GetProperty("runVersion").GetInt32());
        Assert.Equal("4200.0000", run.RootElement.GetProperty("netSettlementCad").GetString());
        Assert.Equal("200.0000", run.RootElement.GetProperty("imbalanceChargeCad").GetString());
        Assert.Equal("200.0000", run.RootElement.GetProperty("restatementDeltaCad").GetString());
        Assert.Equal("FILE-A", run.RootElement.GetProperty("sourceFileId").GetString());
        Assert.EndsWith(":v2", run.RootElement.GetProperty("idempotencyKey").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_1_is_unchanged_after_a_revision()
    {
        var (hourId, _) = await SettledHour();
        var before = (await Runs(hourId))[0].GetRawText();

        await Revise(hourId, "FILE-A");

        var runs = await Runs(hourId);
        Assert.Equal(2, runs.GetArrayLength());
        Assert.Equal(before, runs[0].GetRawText());
        Assert.Equal("4000.0000", runs[0].GetProperty("netSettlementCad").GetString());
    }

    [Fact]
    public async Task Each_run_keeps_the_readings_it_used()
    {
        var (hourId, _) = await SettledHour();
        await Revise(hourId, "FILE-A");

        var runs = await Runs(hourId);

        Assert.Equal("8.333333333333333333333333333", runs[0].GetProperty("meterIntervals")[0].GetProperty("actualMwh").GetString());
        Assert.Equal("8.666666666666666666666666667", runs[1].GetProperty("meterIntervals")[0].GetProperty("actualMwh").GetString());
        Assert.Equal("104.0000", runs[1].GetProperty("rtActualMwh").GetString());
    }

    [Fact]
    public async Task The_new_run_keeps_the_trades_and_prices_of_the_first()
    {
        var (hourId, account) = await SettledHour();
        await Revise(hourId, "FILE-A");

        await using var db = api.NewContext();
        var second = await db.SettlementRuns.SingleAsync(r => r.SettlementHour!.AccountId == account && r.RunVersion == 2);
        using var inputs = JsonDocument.Parse(second.InputsJson);

        Assert.Equal("T-1", inputs.RootElement.GetProperty("trades")[0].GetProperty("tradeId").GetString());
        Assert.Equal(50m, inputs.RootElement.GetProperty("rtPrice").GetProperty("energyComp").GetDecimal());
    }

    [Fact]
    public async Task A_file_with_11_readings_is_refused_and_nothing_is_stored()
    {
        var (hourId, _) = await SettledHour();

        var response = await Revise(hourId, "FILE-A", readings: 11);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(1, (await Runs(hourId)).GetArrayLength());
    }

    [Fact]
    public async Task A_revision_for_an_unknown_hour_is_refused()
    {
        var response = await Revise(Guid.NewGuid(), "FILE-A");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    [Trait("Lesson08", "bug-in-the-starting-system")]
    public async Task KNOWN_BUG_the_same_file_sent_twice_creates_a_third_run()
    {
        // This test records what the starting system does wrong. The lesson is to make it stop. It is not part of the
        // verification tests: the reference solution deletes it, and the learner's tests say the opposite.
        var (hourId, _) = await SettledHour();

        await Revise(hourId, "FILE-A");
        await Revise(hourId, "FILE-A");

        Assert.Equal(3, (await Runs(hourId)).GetArrayLength());
    }
}
