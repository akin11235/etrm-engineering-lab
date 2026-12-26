using System.Net;
using System.Text.Json;

namespace EngineeringLab.Api.Tests;

[Collection("api")]
public class PageTests(ApiFixture api)
{
    [Fact]
    public async Task The_state_page_is_served_at_the_root()
    {
        var response = await api.Client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("id=\"app-drawer\"", html, StringComparison.Ordinal);
        Assert.Contains("The data model", html, StringComparison.Ordinal);
        Assert.Contains("The business situation", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_sample_request_the_page_sends_is_the_lesson_sample_file()
    {
        var response = await api.Client.GetAsync("/samples/settle-hour.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var sample = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("ACCT-TOR", sample.RootElement.GetProperty("accountId").GetString());
        Assert.Equal(12, sample.RootElement.GetProperty("meterIntervals").GetArrayLength());
    }

    [Fact]
    public async Task The_data_model_is_read_from_the_real_schema()
    {
        var response = await api.Client.GetAsync("/data-model");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var model = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var tables = model.RootElement.GetProperty("tables").EnumerateArray().ToDictionary(t => t.GetProperty("name").GetString()!);
        Assert.Equal(["delivery_periods", "sender.meter_files", "settlement_statements"], tables.Keys.Order(StringComparer.Ordinal));

        var net = tables["settlement_statements"].GetProperty("columns").EnumerateArray()
            .Single(c => c.GetProperty("name").GetString() == "net_settlement_cad");
        Assert.Equal("numeric(18,4)", net.GetProperty("type").GetString());

        var link = Assert.Single(model.RootElement.GetProperty("foreignKeys").EnumerateArray());
        Assert.Equal("settlement_statements", link.GetProperty("fromTable").GetString());
        Assert.Equal("delivery_periods", link.GetProperty("toTable").GetString());
    }

    [Theory]
    [InlineData("levels.json")]
    [InlineData("ticket.html")]
    [InlineData("standard/hints.html")]
    public async Task The_level_content_the_page_fills_in_is_served(string file)
    {
        var response = await api.Client.GetAsync($"/level/{file}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(await response.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task The_three_help_levels_are_listed_most_help_first()
    {
        using var list = JsonDocument.Parse(await api.Client.GetStringAsync("/level/levels.json"));

        var ids = list.RootElement.GetProperty("levels").EnumerateArray().Select(l => l.GetProperty("id").GetString()!).ToArray();
        Assert.Equal(["guided", "standard", "senior-dev"], ids);
    }

    [Fact]
    public async Task A_level_that_is_not_in_this_download_is_not_served()
    {
        // Which real levels exist depends on the download, so use a name that never exists.
        var response = await api.Client.GetAsync("/level/no-such-level/hints.html");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_lesson_rail_lists_27_lessons_in_5_parts_numbered_in_order()
    {
        var response = await api.Client.GetAsync("/lessons.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var parts = doc.RootElement.GetProperty("parts").EnumerateArray().ToList();
        Assert.Equal(5, parts.Count);
        var numbers = parts.SelectMany(p => p.GetProperty("lessons").EnumerateArray())
            .Select(l => l.GetProperty("n").GetInt32()).ToList();
        Assert.Equal(Enumerable.Range(1, 27), numbers);
        var built = parts.SelectMany(p => p.GetProperty("lessons").EnumerateArray())
            .Where(l => l.GetProperty("status").GetString() == "built").Select(l => l.GetProperty("n").GetInt32());
        Assert.Contains(8, built);
    }

    [Theory]
    [InlineData("/theme.css", "text/css")]
    [InlineData("/troubleshoot/common.html", "text/html")]
    [InlineData("/troubleshoot/lesson.html", "text/html")]
    [InlineData("/fonts/space-grotesk-latin-700-normal.woff2", "font/woff2")]
    [InlineData("/fonts/ibm-plex-sans-latin-400-normal.woff2", "font/woff2")]
    [InlineData("/fonts/ibm-plex-mono-latin-500-normal.woff2", "font/woff2")]
    public async Task The_theme_and_its_fonts_are_served_by_the_app_itself(string path, string contentType)
    {
        var response = await api.Client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(contentType, response.Content.Headers.ContentType?.MediaType);
    }
}
