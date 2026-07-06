using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using PlanManagementSystem.Application.Abstractions.Persistence;
using PlanManagementSystem.Domain.Abstractions;
using PlanManagementSystem.Infrastructure.Persistence;
using PlanManagementSystem.Infrastructure.Services;

namespace PlanManagementSystem.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IPlanRepository>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddSingleton<IClock, SystemClock>();

        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>(name: "database", failureStatus: HealthStatus.Unhealthy);

        return services;
    }
}