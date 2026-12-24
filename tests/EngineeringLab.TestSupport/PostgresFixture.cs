using EngineeringLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace EngineeringLab.TestSupport;

/// <summary>
/// Starts one real PostgreSQL in Docker for the whole test class and builds the schema with the migrations,
/// so tests run against the same database engine and schema as the app. It is thrown away afterwards.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17").Build();

    public string ConnectionString => _container.GetConnectionString();

    public LabDbContext NewContext() =>
        new(new DbContextOptionsBuilder<LabDbContext>().UseNpgsql(ConnectionString).Options);

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var db = NewContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();
}
