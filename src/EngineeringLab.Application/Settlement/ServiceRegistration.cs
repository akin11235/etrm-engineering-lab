using Microsoft.Extensions.DependencyInjection;

namespace EngineeringLab.Application.Settlement;

public static class ServiceRegistration
{
    public static IServiceCollection AddSettlementApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<SettlementStatementService>();
        return services;
    }
}
