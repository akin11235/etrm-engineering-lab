using System.Globalization;
using System.Text.Json;
using EngineeringLab.Api.Settlement;
using EngineeringLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineeringLab.Api.Sender;

/// <summary>
/// The external meter data provider, played by this app so a learner can see both ends of the integration.
/// It has its own table of files and its own record of what it has sent. It never writes to the settlement tables:
/// the receiver only learns about a file when the file is posted to the receiver's own routes.
/// </summary>
public static class SenderEndpoints
{
    private const string OriginalFileId = "METER-2026-07-15-ORIGINAL-1";

    public static IEndpointRouteBuilder MapSenderEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet("/sender/files", async (LabDbContext db, CancellationToken ct) =>
        {
            await EnsureFilesAsync(db, ct);
            var files = await db.MeterFiles.AsNoTracking().OrderBy(f => f.FileType == "Original" ? 0 : 1).ThenBy(f => f.FileId).ToListAsync(ct);
            return Results.Ok(files.Select(Describe));
        }).WithName("SenderFiles");

        // Sending: the provider records that it sent the file (every time, even a repeat) and hands over the file.
        // The caller then posts it to the receiver.
        app.MapPost("/sender/files/{fileId}/send", async (string fileId, LabDbContext db, TimeProvider clock, CancellationToken ct) =>
        {
            await EnsureFilesAsync(db, ct);
            var now = clock.GetUtcNow();
            var changed = await db.MeterFiles.Where(f => f.FileId == fileId)
                .ExecuteUpdateAsync(s => s.SetProperty(f => f.TimesSent, f => f.TimesSent + 1).SetProperty(f => f.LastSentAt, now), ct);
            if (changed == 0)
            {
                return Results.Problem(detail: $"The provider has no file {fileId}", title: "Not found", statusCode: StatusCodes.Status404NotFound);
            }

            var file = await db.MeterFiles.AsNoTracking().SingleAsync(f => f.FileId == fileId, ct);
            return Results.Ok(Describe(file));
        }).WithName("SenderSend");

        return app;
    }

    private static object Describe(MeterFileRow file) => new
    {
        fileId = file.FileId,
        fileType = file.FileType,
        accountId = file.AccountId,
        nodeId = file.NodeId,
        periodStart = file.PeriodStart,
        periodEnd = file.PeriodEnd,
        totalMwh = file.TotalMwh.ToString("0.0000", CultureInfo.InvariantCulture),
        timesSent = file.TimesSent,
        lastSentAt = file.LastSentAt,
        meterIntervals = JsonDocument.Parse(file.ReadingsJson).RootElement.Clone(),
    };

    /// <summary>The provider's two files for the lesson's period, taken from the sample files. Created the first time anyone asks.</summary>
    private static async Task EnsureFilesAsync(LabDbContext db, CancellationToken ct)
    {
        if (await db.MeterFiles.AnyAsync(ct))
        {
            return;
        }

        var settle = ReadSample("settle-hour.json");
        var corrected = ReadSample("corrected-meter-file.json");
        var start = settle.GetProperty("periodStart").GetDateTimeOffset();
        var end = settle.GetProperty("periodEnd").GetDateTimeOffset();
        var account = settle.GetProperty("accountId").GetString()!;
        var node = settle.GetProperty("nodeId").GetString()!;

        db.MeterFiles.AddRange(
            NewFile(OriginalFileId, "Original", account, node, start, end, settle.GetProperty("meterIntervals")),
            NewFile(corrected.GetProperty("sourceFileId").GetString()!, "Corrected", account, node, start, end, corrected.GetProperty("meterIntervals")));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Another request created them at the same moment.
            db.ChangeTracker.Clear();
        }
    }

    private static MeterFileRow NewFile(string id, string type, string account, string node, DateTimeOffset start, DateTimeOffset end, JsonElement readings) => new()
    {
        FileId = id,
        FileType = type,
        AccountId = account,
        NodeId = node,
        PeriodStart = start,
        PeriodEnd = end,
        TotalMwh = Math.Round(readings.EnumerateArray().Sum(r => decimal.Parse(r.GetProperty("actualMwh").GetString()!, CultureInfo.InvariantCulture)), 4),
        ReadingsJson = readings.GetRawText(),
    };

    private static JsonElement ReadSample(string name)
    {
        using var stream = typeof(SettlementEndpoints).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The embedded sample file {name} is missing");
        return JsonDocument.Parse(stream).RootElement.Clone();
    }
}
