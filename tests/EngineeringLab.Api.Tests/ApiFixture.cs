using EngineeringLab.Infrastructure.Persistence;
using EngineeringLab.TestSupport;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EngineeringLab.Api.Tests;

/// <summary>The real app, in memory, talking to a real PostgreSQL in Docker. One per test run, shared by every test.</summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgresFixture _database = new();
    private WebApplicationFactory<Program>? _factory;

    public HttpClient Client { get; private set; } = null!;

    /// <summary>A direct connection to the same database, for checking what was really stored.</summary>
    public LabDbContext NewContext() => _database.NewContext();

    /// <summary>A client for the same app and database, with one setting changed.</summary>
    public HttpClient CreateClientWithSetting(string key, string value) =>
        _factory!.WithWebHostBuilder(builder => builder.UseSetting(key, value)).CreateClient();

    public async Task InitializeAsync()
    {
        await _database.InitializeAsync();
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:Lab", _database.ConnectionString));
        Client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        await _database.DisposeAsync();
    }
}

[CollectionDefinition("api")]
public sealed class ApiTestGroup : ICollectionFixture<ApiFixture>;
