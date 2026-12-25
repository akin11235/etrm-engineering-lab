using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace EngineeringLab.Api.Tests;

[Collection("api")]
public class SettleHourTests(ApiFixture api)
{
    private static async Task<JsonElement> ReadJson(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.Clone();
    }

    [Fact]
    public async Task Settling_an_hour_stores_run_1_with_a_net_settlement_of_4000()
    {
        var response = await api.Client.PostAsJsonAsync("/settlement-statements", SampleHour.Request(SampleHour.NewAccount()));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadJson(response);
        var run = Assert.Single(body.GetProperty("statements").EnumerateArray());
        Assert.Equal(1, run.GetProperty("statementVersion").GetInt32());
        Assert.Equal("4000.0000", run.GetProperty("netSettlementCad").GetString());
        Assert.Equal("4000.0000", run.GetProperty("daChargeCad").GetString());
        Assert.Equal("0.0000", run.GetProperty("imbalanceChargeCad").GetString());
        Assert.Equal(JsonValueKind.Null, run.GetProperty("restatementDeltaCad").ValueKind);
        Assert.Equal(JsonValueKind.Null, run.GetProperty("sourceFileId").ValueKind);
        Assert.EndsWith(":v1", run.GetProperty("idempotencyKey").GetString(), StringComparison.Ordinal);
        Assert.Equal($"/settlement-statements/{body.GetProperty("deliveryPeriodId").GetGuid()}", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task A_settled_hour_can_be_read_back_with_its_readings()
    {
        var created = await api.Client.PostAsJsonAsync("/settlement-statements", SampleHour.Request(SampleHour.NewAccount()));

        var response = await api.Client.GetAsync(created.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var run = (await ReadJson(response)).GetProperty("statements")[0];
        Assert.Equal("4000.0000", run.GetProperty("netSettlementCad").GetString());
        var readings = run.GetProperty("meterIntervals");
        Assert.Equal(12, readings.GetArrayLength());
        // Each reading is a decimal string with all its digits, so nothing is lost on the way back.
        Assert.Equal("8.333333333333333333333333333", readings[0].GetProperty("actualMwh").GetString());
    }

    [Fact]
    public async Task The_run_keeps_the_inputs_it_used()
    {
        var account = SampleHour.NewAccount();
        await api.Client.PostAsJsonAsync("/settlement-statements", SampleHour.Request(account));

        await using var db = api.NewContext();
        var stored = await db.SettlementStatements.SingleAsync(r => r.DeliveryPeriod!.AccountId == account);
        using var inputs = JsonDocument.Parse(stored.InputsJson);

        Assert.Equal("T-1", inputs.RootElement.GetProperty("trades")[0].GetProperty("tradeId").GetString());
        Assert.Equal(40m, inputs.RootElement.GetProperty("daPrice").GetProperty("energyComp").GetDecimal());
        Assert.Equal(50m, inputs.RootElement.GetProperty("rtPrice").GetProperty("energyComp").GetDecimal());
        Assert.Equal(12, inputs.RootElement.GetProperty("meterIntervals").GetArrayLength());
    }

    [Fact]
    public async Task A_file_with_11_readings_is_refused_and_nothing_is_stored()
    {
        var account = SampleHour.NewAccount();

        var response = await api.Client.PostAsJsonAsync("/settlement-statements", SampleHour.Request(account, readings: 11));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("expected 12", (await ReadJson(response)).GetProperty("detail").GetString(), StringComparison.Ordinal);
        await using var db = api.NewContext();
        Assert.False(await db.DeliveryPeriods.AnyAsync(h => h.AccountId == account));
    }

    [Fact]
    public async Task A_delivery_period_that_does_not_start_on_the_hour_is_refused()
    {
        var request = SampleHour.Request(SampleHour.NewAccount());
        var json = JsonSerializer.Serialize(request).Replace("14:00:00Z\",\"periodEnd", "14:30:00Z\",\"periodEnd", StringComparison.Ordinal);

        var response = await api.Client.PostAsync("/settlement-statements", new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task A_delivery_period_that_is_not_one_hour_long_is_refused()
    {
        var request = SampleHour.Request(SampleHour.NewAccount());
        var json = JsonSerializer.Serialize(request).Replace("15:00:00Z\",\"trades", "14:30:00Z\",\"trades", StringComparison.Ordinal);

        var response = await api.Client.PostAsync("/settlement-statements", new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Settling_the_same_hour_twice_is_refused_and_keeps_one_run()
    {
        var account = SampleHour.NewAccount();
        await api.Client.PostAsJsonAsync("/settlement-statements", SampleHour.Request(account));

        var again = await api.Client.PostAsJsonAsync("/settlement-statements", SampleHour.Request(account));

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        await using var db = api.NewContext();
        Assert.Equal(1, await db.SettlementStatements.CountAsync(r => r.DeliveryPeriod!.AccountId == account));
    }

    [Fact]
    public async Task An_unknown_hour_is_not_found()
    {
        var response = await api.Client.GetAsync($"/settlement-statements/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_settled_hour_appears_in_the_list_of_hours()
    {
        var account = SampleHour.NewAccount();
        await api.Client.PostAsJsonAsync("/settlement-statements", SampleHour.Request(account));

        var list = await ReadJson(await api.Client.GetAsync("/settlement-statements"));

        var line = list.EnumerateArray().Single(h => h.GetProperty("accountId").GetString() == account);
        Assert.Equal(1, line.GetProperty("statementCount").GetInt32());
        Assert.Equal("4000.0000", line.GetProperty("latestNetSettlementCad").GetString());
    }
}
