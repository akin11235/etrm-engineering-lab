using EngineeringLab.Application.Settlement;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EngineeringLab.Infrastructure.Persistence;

public static class ServiceRegistration
{
    /// <summary>
    /// Registers the database and the run store. The connection string is read when first needed, not here,
    /// so tests can supply their own through configuration.
    /// </summary>
    public static IServiceCollection AddLabPersistence(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddDbContext<LabDbContext>((provider, options) =>
        {
            var connection = provider.GetRequiredService<IConfiguration>().GetConnectionString("Lab")
                ?? throw new InvalidOperationException("No connection string named 'Lab'. See appsettings.Development.json.");
            options.UseNpgsql(connection);
        });
        services.AddScoped<ISettlementStatementStore, EfSettlementStatementStore>();
        return services;
    }
}
