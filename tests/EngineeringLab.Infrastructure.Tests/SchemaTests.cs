using EngineeringLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using EngineeringLab.TestSupport;
using Npgsql;

namespace EngineeringLab.Infrastructure.Tests;

public sealed class SchemaTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private static readonly DateTimeOffset Hour = new(2026, 7, 15, 14, 0, 0, TimeSpan.Zero);

    private static SettlementStatementRow NewRun(Guid hourId, int version, string inputsJson, decimal net) => new()
    {
        Id = Guid.NewGuid(),
        DeliveryPeriodId = hourId,
        StatementVersion = version,
        IdempotencyKey = $"ACCT-TOR:TORONTO-ZONE:{Hour:O}:v{version}",
        InputsJson = inputsJson,
        NetSettlementCad = net,
        RecordedAt = DateTimeOffset.UtcNow,
    };

    [Fact]
    public async Task The_migration_builds_both_tables_from_an_empty_database()
    {
        await using var db = postgres.NewContext();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Contains(await db.Database.GetAppliedMigrationsAsync(), m => m.EndsWith("CreateSettlementTables", StringComparison.Ordinal));
        // The tables exist and can be queried. (The tests share one database, so they are not necessarily empty.)
        Assert.True(await db.DeliveryPeriods.CountAsync() >= 0);
        Assert.True(await db.SettlementStatements.CountAsync() >= 0);
    }

    [Fact]
    public async Task A_run_is_saved_and_read_back_exactly()
    {
        // Twenty-eight significant digits: more than a double can hold, and more than a lossy column would keep.
        const string inputs = """{"meter":[{"start":"2026-07-15T14:00:00Z","mwh":8.3333333333333333333333333333}]}""";
        var hour = new DeliveryPeriodRow
        {
            Id = Guid.NewGuid(),
            AccountId = "ACCT-TOR",
            NodeId = "TORONTO-ZONE",
            PeriodStart = Hour,
            PeriodEnd = Hour.AddHours(1),
        };
        var run = NewRun(hour.Id, 1, inputs, 4000.1235m);
        run.DaChargeCad = 4000m;
        run.RestatementDeltaCad = null;
        hour.Statements.Add(run);

        await using (var write = postgres.NewContext())
        {
            write.DeliveryPeriods.Add(hour);
            await write.SaveChangesAsync();
        }

        await using var read = postgres.NewContext();
        var saved = await read.SettlementStatements.SingleAsync(r => r.Id == run.Id);

        Assert.Equal(4000.1235m, saved.NetSettlementCad);
        Assert.Equal(4000m, saved.DaChargeCad);
        Assert.Null(saved.RestatementDeltaCad);
        Assert.Null(saved.SourceFileId);

        // jsonb keeps the data, not the spacing, so compare the numbers inside it.
        var mwh = System.Text.Json.JsonDocument.Parse(saved.InputsJson)
            .RootElement.GetProperty("meter")[0].GetProperty("mwh").GetDecimal();
        Assert.Equal(8.3333333333333333333333333333m, mwh);
    }

    [Fact]
    public async Task The_same_run_version_cannot_be_stored_twice_for_one_hour()
    {
        var hour = new DeliveryPeriodRow
        {
            Id = Guid.NewGuid(),
            AccountId = "ACCT-DUP",
            NodeId = "TORONTO-ZONE",
            PeriodStart = Hour,
            PeriodEnd = Hour.AddHours(1),
        };
        hour.Statements.Add(NewRun(hour.Id, 1, "{}", 1m));
        hour.Statements.Add(NewRun(hour.Id, 1, "{}", 2m));

        await using var db = postgres.NewContext();
        db.DeliveryPeriods.Add(hour);

        var failure = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.UniqueViolation, ((PostgresException)failure.InnerException!).SqlState);
    }

    [Fact]
    public async Task An_hour_with_runs_cannot_be_deleted()
    {
        var hour = new DeliveryPeriodRow
        {
            Id = Guid.NewGuid(),
            AccountId = "ACCT-KEEP",
            NodeId = "TORONTO-ZONE",
            PeriodStart = Hour,
            PeriodEnd = Hour.AddHours(1),
        };
        hour.Statements.Add(NewRun(hour.Id, 1, "{}", 1m));
        await using (var write = postgres.NewContext())
        {
            write.DeliveryPeriods.Add(hour);
            await write.SaveChangesAsync();
        }

        await using var db = postgres.NewContext();
        var failure = await Assert.ThrowsAsync<PostgresException>(
            () => db.DeliveryPeriods.Where(h => h.Id == hour.Id).ExecuteDeleteAsync());

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, failure.SqlState);
    }
}
