using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace EngineeringLab.Api.Tests;

/// <summary>"Start again" empties the practice data. These tests run one at a time with the others, so they cannot clear a hour another test is using.</summary>
[Collection("api")]
public class StartAgainTests(ApiFixture api)
{
    [Fact]
    public async Task Starting_again_removes_every_hour_and_run()
    {
        var account = SampleHour.NewAccount();
        var created = await api.Client.PostAsJsonAsync("/settlement-statements", SampleHour.Request(account));
        await api.Client.PostAsJsonAsync($"{created.Headers.Location}/revisions", SampleHour.Revision("FILE-A"));

        var response = await api.Client.PostAsync("/lesson/reset", content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await using var db = api.NewContext();
        Assert.Equal(0, await db.DeliveryPeriods.CountAsync());
        Assert.Equal(0, await db.SettlementStatements.CountAsync());
    }

    [Fact]
    public async Task After_starting_again_the_same_hour_can_be_settled_again()
    {
        var account = SampleHour.NewAccount();
        await api.Client.PostAsJsonAsync("/settlement-statements", SampleHour.Request(account));
        await api.Client.PostAsync("/lesson/reset", content: null);

        var again = await api.Client.PostAsJsonAsync("/settlement-statements", SampleHour.Request(account));

        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
    }

    [Fact]
    public async Task Starting_again_is_refused_when_it_is_not_switched_on_and_nothing_is_deleted()
    {
        var account = SampleHour.NewAccount();
        await api.Client.PostAsJsonAsync("/settlement-statements", SampleHour.Request(account));
        using var locked = api.CreateClientWithSetting("Lesson:AllowReset", "false");

        var response = await locked.PostAsync("/lesson/reset", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await using var db = api.NewContext();
        Assert.True(await db.DeliveryPeriods.AnyAsync(h => h.AccountId == account));
    }
}
