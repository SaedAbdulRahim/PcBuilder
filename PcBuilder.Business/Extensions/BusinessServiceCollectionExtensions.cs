using Microsoft.Extensions.DependencyInjection;
using PcBuilder.Business.Compatibility;
using PcBuilder.Business.Compatibility.Rules;
using PcBuilder.Business.Services;
using PcBuilder.Business.Services.Interfaces;

namespace PcBuilder.Business.Extensions;

/// <summary>
/// Dependency injection registration helpers for the Business layer services and compatibility rules.
/// </summary>
public static class BusinessServiceCollectionExtensions
{
    public static IServiceCollection AddBusiness(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Strategy Pattern — PC Compatibility Rules
        services.AddScoped<ICompatibilityRule, SocketMatchRule>();
        services.AddScoped<ICompatibilityRule, RamTypeMatchRule>();
        services.AddScoped<ICompatibilityRule, PsuWattageRule>();
        services.AddScoped<ICompatibilityRule, FormFactorRule>();
        services.AddScoped<ICompatibilityChecker, CompatibilityChecker>();

        // Core Application Services
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<ITechnicianService, TechnicianService>();
        services.AddScoped<IPartService, PartService>();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<IBuildService, BuildService>();
        services.AddScoped<IDashboardService, DashboardService>();

        return services;
    }
}
