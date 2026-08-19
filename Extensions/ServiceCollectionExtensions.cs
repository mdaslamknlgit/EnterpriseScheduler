using Microsoft.Extensions.DependencyInjection;
using MPC.Scheduler.Blazor.Services;

namespace MPC.Scheduler.Blazor.Extensions;

/// <summary>
/// DI extension methods for registering the Enterprise Scheduler services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers Enterprise Scheduler services and components with the DI container.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddEnterpriseScheduler(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);       

        services.AddScoped<BrowserTimeZoneContext>();
        services.AddScoped<ICronExpressionService, CronExpressionService>();
        services.AddScoped<ICronTimeZoneService, CronTimeZoneService>();
        services.AddScoped<CronParserService>();

        return services;
    }
}
