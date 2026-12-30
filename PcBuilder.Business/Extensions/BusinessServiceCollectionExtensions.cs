using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PcBuilder.Business.AI;
using PcBuilder.Business.Compatibility;
using PcBuilder.Business.Compatibility.Rules;
using PcBuilder.Business.Services;
using PcBuilder.Business.Services.Interfaces;

namespace PcBuilder.Business.Extensions;

/// <summary>
/// Dependency injection registration helpers for the Business layer services, compatibility rules, and AI integration.
/// </summary>
public static class BusinessServiceCollectionExtensions
{
    public static IServiceCollection AddBusiness(
        this IServiceCollection services,
        IConfiguration? configuration = null)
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

        // AI Settings, HttpClient, Offline Fallback & Gemini Live Service
        services.AddSingleton(sp =>
        {
            var cfg = configuration ?? sp.GetService<IConfiguration>();
            return AiSettings.FromConfiguration(cfg);
        });

        services.AddSingleton(_ => new HttpClient(new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(10)
        }));

        services.AddScoped<OfflineAiFallbackService>();
        services.AddScoped<IAiService, GeminiAiService>();

        return services;
    }
}
