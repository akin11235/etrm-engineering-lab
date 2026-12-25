using System.Text.Json;
using System.Text.Json.Serialization;
using EngineeringLab.Application.Settlement;
using EngineeringLab.Domain.Settlement;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EngineeringLab.Infrastructure.Persistence;

public sealed class EfSettlementStatementStore(LabDbContext db) : ISettlementStatementStore
{
    private static readonly JsonSerializerOptions SnapshotJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task<StoredPeriod> AddPeriodWithFirstStatementAsync(
        string accountId,
        string nodeId,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        StoredStatement firstStatement,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(firstStatement);

        var period = new DeliveryPeriodRow
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            NodeId = nodeId,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
        };
        period.Statements.Add(ToRow(period.Id, firstStatement));
        db.DeliveryPeriods.Add(period);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new PeriodAlreadySettledException(
                $"{accountId} at {nodeId} for {periodStart.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)} UTC has already been settled");
        }

        return ToStoredPeriod(period);
    }

    public async Task ResetAllAsync(CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SettlementStatements.ExecuteDeleteAsync(cancellationToken);
        await db.DeliveryPeriods.ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task AddStatementAsync(Guid deliveryPeriodId, StoredStatement statement, CancellationToken cancellationToken)
    {
        db.SettlementStatements.Add(ToRow(deliveryPeriodId, statement));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        // Two copies of one file arriving together race for the same statement version, so the loser can hit either unique index.
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new DuplicateSourceFileException();
        }
    }

    public async Task<IReadOnlyList<StoredPeriodSummary>> ListRecentAsync(int limit, CancellationToken cancellationToken)
    {
        var rows = await db.DeliveryPeriods.AsNoTracking()
            .OrderByDescending(p => p.Statements.Max(s => s.RecordedAt))
            .Take(limit)
            .Select(p => new
            {
                p.Id,
                p.AccountId,
                p.NodeId,
                p.PeriodStart,
                p.PeriodEnd,
                StatementCount = p.Statements.Count,
                Latest = p.Statements.OrderByDescending(s => s.StatementVersion).Select(s => s.NetSettlementCad).First(),
            })
            .ToListAsync(cancellationToken);
        return [.. rows.Select(r => new StoredPeriodSummary(r.Id, r.AccountId, r.NodeId, r.PeriodStart, r.PeriodEnd, r.StatementCount, r.Latest))];
    }

    public async Task<StoredPeriod?> FindAsync(Guid deliveryPeriodId, CancellationToken cancellationToken)
    {
        var period = await db.DeliveryPeriods.AsNoTracking()
            .Include(p => p.Statements)
            .SingleOrDefaultAsync(p => p.Id == deliveryPeriodId, cancellationToken);
        return period is null ? null : ToStoredPeriod(period);
    }

    private static SettlementStatementRow ToRow(Guid periodId, StoredStatement statement) => new()
    {
        Id = Guid.NewGuid(),
        DeliveryPeriodId = periodId,
        StatementVersion = statement.Statement.RunVersion,
        SourceFileId = statement.SourceFileId,
        IdempotencyKey = statement.Statement.IdempotencyKey,
        DaScheduledMwh = statement.Statement.DaScheduledMwh,
        RtActualMwh = statement.Statement.RtActualMwh,
        ImbalanceMwh = statement.Statement.ImbalanceMwh,
        DaLmp = statement.Statement.DaLmp,
        RtLmp = statement.Statement.RtLmp,
        DaChargeCad = statement.Statement.DaChargeCad,
        ImbalanceChargeCad = statement.Statement.ImbalanceChargeCad,
        FinSwapPnlCad = statement.Statement.FinSwapPnlCad,
        NetSettlementCad = statement.Statement.NetSettlementCad,
        RestatementDeltaCad = statement.RestatementDeltaCad,
        InputsJson = JsonSerializer.Serialize(statement.Inputs, SnapshotJson),
        RecordedAt = statement.RecordedAt,
    };

    private static StoredPeriod ToStoredPeriod(DeliveryPeriodRow period) => new(
        period.Id,
        period.AccountId,
        period.NodeId,
        period.PeriodStart,
        period.PeriodEnd,
        [.. period.Statements.OrderBy(s => s.StatementVersion).Select(ToStoredStatement)]);

    private static StoredStatement ToStoredStatement(SettlementStatementRow row)
    {
        var inputs = JsonSerializer.Deserialize<InputsSnapshot>(row.InputsJson, SnapshotJson)
            ?? throw new InvalidOperationException($"Statement {row.Id} has no stored inputs");
        var statement = new HourlySettlementStatement(
            row.IdempotencyKey,
            row.StatementVersion,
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
        return new StoredStatement(statement, row.SourceFileId, row.RestatementDeltaCad, inputs, row.RecordedAt);
    }
}
