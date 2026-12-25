using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EngineeringLab.Infrastructure.Persistence;

/// <summary>Used only by the <c>dotnet ef</c> tool, which needs to build a context without running the app.</summary>
public sealed class LabDbContextFactory : IDesignTimeDbContextFactory<LabDbContext>
{
    public LabDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("LAB_DB")
            ?? "Host=localhost;Port=55432;Database=engineeringlab;Username=engineeringlab;Password=engineeringlab";
        var options = new DbContextOptionsBuilder<LabDbContext>().UseNpgsql(connection).Options;
        return new LabDbContext(options);
    }
}
