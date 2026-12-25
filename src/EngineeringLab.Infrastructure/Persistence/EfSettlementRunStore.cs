using System.Text.Json;
using System.Text.Json.Serialization;
using EngineeringLab.Application.Settlement;
using EngineeringLab.Domain.Settlement;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EngineeringLab.Infrastructure.Persistence;

public sealed class EfSettlementRunStore(LabDbContext db) : ISettlementRunStore
{
    private static readonly JsonSerializerOptions SnapshotJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task<StoredHour> AddHourWithFirstRunAsync(
        string accountId,
        string nodeId,
        DateTimeOffset deliveryHour,
        StoredRun firstRun,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(firstRun);

        var hour = new SettlementHourRow
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            NodeId = nodeId,
            DeliveryHour = deliveryHour,
        };
        hour.Runs.Add(ToRow(hour.Id, firstRun));
        db.SettlementHours.Add(hour);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new HourAlreadySettledException(
                $"{accountId} at {nodeId} for {deliveryHour.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)} UTC has already been settled");
        }

        return ToStoredHour(hour);
    }

    public async Task ResetAllAsync(CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SettlementRuns.ExecuteDeleteAsync(cancellationToken);
        await db.SettlementHours.ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task AddRunAsync(Guid settlementHourId, StoredRun run, CancellationToken cancellationToken)
    {
        db.SettlementRuns.Add(ToRow(settlementHourId, run));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        // Two copies of one file arriving together race for the same run version, so the loser can hit either unique index.
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new DuplicateSourceFileException();
        }
    }

    public async Task<IReadOnlyList<StoredHourSummary>> ListRecentAsync(int limit, CancellationToken cancellationToken)
    {
        var rows = await db.SettlementHours.AsNoTracking()
            .OrderByDescending(h => h.Runs.Max(r => r.RecordedAt))
            .Take(limit)
            .Select(h => new
            {
                h.Id,
                h.AccountId,
                h.NodeId,
                h.DeliveryHour,
                RunCount = h.Runs.Count,
                Latest = h.Runs.OrderByDescending(r => r.RunVersion).Select(r => r.NetSettlementCad).First(),
            })
            .ToListAsync(cancellationToken);
        return [.. rows.Select(r => new StoredHourSummary(r.Id, r.AccountId, r.NodeId, r.DeliveryHour, r.RunCount, r.Latest))];
    }

    public async Task<StoredHour?> FindAsync(Guid settlementHourId, CancellationToken cancellationToken)
    {
        var hour = await db.SettlementHours.AsNoTracking()
            .Include(h => h.Runs)
            .SingleOrDefaultAsync(h => h.Id == settlementHourId, cancellationToken);
        return hour is null ? null : ToStoredHour(hour);
    }

    private static SettlementRunRow ToRow(Guid hourId, StoredRun run) => new()
    {
        Id = Guid.NewGuid(),
        SettlementHourId = hourId,
        RunVersion = run.Statement.RunVersion,
        SourceFileId = run.SourceFileId,
        IdempotencyKey = run.Statement.IdempotencyKey,
        DaScheduledMwh = run.Statement.DaScheduledMwh,
        RtActualMwh = run.Statement.RtActualMwh,
        ImbalanceMwh = run.Statement.ImbalanceMwh,
        DaLmp = run.Statement.DaLmp,
        RtLmp = run.Statement.RtLmp,
        DaChargeCad = run.Statement.DaChargeCad,
        ImbalanceChargeCad = run.Statement.ImbalanceChargeCad,
        FinSwapPnlCad = run.Statement.FinSwapPnlCad,
        NetSettlementCad = run.Statement.NetSettlementCad,
        RestatementDeltaCad = run.RestatementDeltaCad,
        InputsJson = JsonSerializer.Serialize(run.Inputs, SnapshotJson),
        RecordedAt = run.RecordedAt,
    };

    private static StoredHour ToStoredHour(SettlementHourRow hour) => new(
        hour.Id,
        hour.AccountId,
        hour.NodeId,
        hour.DeliveryHour,
        [.. hour.Runs.OrderBy(r => r.RunVersion).Select(ToStoredRun)]);

    private static StoredRun ToStoredRun(SettlementRunRow row)
    {
        var inputs = JsonSerializer.Deserialize<InputsSnapshot>(row.InputsJson, SnapshotJson)
            ?? throw new InvalidOperationException($"Run {row.Id} has no stored inputs");
        var statement = new HourlySettlementStatement(
            row.IdempotencyKey,
            row.RunVersion,
            row.DaScheduledMwh,
            row.RtActualMwh,
            row.ImbalanceMwh,
            row.DaLmp,
            row.RtLmp,
            inputs.RtIntervalPrices,
            row.DaChargeCad,
            row.ImbalanceChargeCad,
            row.FinSwapPnlCad,
            row.NetSettlementCad);
        return new StoredRun(statement, row.SourceFileId, row.RestatementDeltaCad, inputs, row.RecordedAt);
    }
}
