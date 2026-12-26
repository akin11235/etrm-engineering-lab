using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace EngineeringLab.Api.Tests;

/// <summary>The external meter data provider: its own files, its own record of what it has sent. These run one at a time with the reset tests.</summary>
[Collection("api")]
public class SenderTests(ApiFixture api)
{
    private async Task<JsonElement> Files()
    {
        await api.Client.PostAsync("/lesson/reset", content: null);
        using var doc = JsonDocument.Parse(await api.Client.GetStringAsync("/sender/files"));
        return doc.RootElement.Clone();
    }

    [Fact]
    public async Task The_provider_has_an_original_and_a_corrected_file_for_the_period()
    {
        var files = await Files();

        Assert.Equal(2, files.GetArrayLength());
        Assert.Equal("Original", files[0].GetProperty("fileType").GetString());
        Assert.Equal("100.0000", files[0].GetProperty("totalMwh").GetString());
        Assert.Equal("Corrected", files[1].GetProperty("fileType").GetString());
        Assert.Equal("104.0000", files[1].GetProperty("totalMwh").GetString());
        Assert.Equal(12, files[1].GetProperty("meterIntervals").GetArrayLength());
        Assert.Equal(0, files[1].GetProperty("timesSent").GetInt32());
    }

    [Fact]
    public async Task Sending_counts_every_send_and_hands_over_the_readings()
    {
        var files = await Files();
        var id = files[1].GetProperty("fileId").GetString();

        await api.Client.PostAsync($"/sender/files/{id}/send", content: null);
        var second = await api.Client.PostAsync($"/sender/files/{id}/send", content: null);

        using var body = JsonDocument.Parse(await second.Content.ReadAsStringAsync());
        Assert.Equal(2, body.RootElement.GetProperty("timesSent").GetInt32());
        Assert.Equal(12, body.RootElement.GetProperty("meterIntervals").GetArrayLength());
        Assert.Equal(JsonValueKind.String, body.RootElement.GetProperty("lastSentAt").ValueKind);
    }

    [Fact]
    public async Task Sending_an_unknown_file_is_not_found()
    {
        var response = await api.Client.PostAsync("/sender/files/NO-SUCH-FILE/send", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Starting_again_makes_the_provider_forget_what_it_sent_but_keeps_its_files()
    {
        var files = await Files();
        await api.Client.PostAsync($"/sender/files/{files[0].GetProperty("fileId").GetString()}/send", content: null);

        await api.Client.PostAsync("/lesson/reset", content: null);

        await using var db = api.NewContext();
        Assert.Equal(2, await db.MeterFiles.CountAsync());
        Assert.Equal(0, await db.MeterFiles.SumAsync(f => f.TimesSent));
    }

    [Fact]
    public async Task The_receiver_stores_the_source_file_id_of_the_first_statement_when_it_is_given()
    {
        var account = SampleHour.NewAccount();
        var request = JsonSerializer.SerializeToNode(SampleHour.Request(account))!.AsObject();
        request["sourceFileId"] = "FILE-ORIGINAL";

        var created = await api.Client.PostAsJsonAsync("/settlement-statements", request);

        using var body = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        Assert.Equal("FILE-ORIGINAL", body.RootElement.GetProperty("statements")[0].GetProperty("sourceFileId").GetString());
    }
}
