using ItgHub.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ItgHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(NormalizeConnectionString(config.GetConnectionString("Default"))));
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddHttpClient<IAiClient, HttpAiClient>(c =>
        {
            c.BaseAddress = new Uri(config["AiService:BaseUrl"] ?? "http://localhost:8000");
            c.Timeout = TimeSpan.FromSeconds(20);
        });
        services.AddScoped<TicketService>();
        return services;
    }

    /// <summary>Hosts like Neon give a URL (postgres://user:pass@host/db). Npgsql wants key=value pairs; convert if needed.</summary>
    public static string NormalizeConnectionString(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        if (!value.StartsWith("postgres://") && !value.StartsWith("postgresql://")) return value;

        var uri = new Uri(value);
        var user = uri.UserInfo.Split(':', 2);
        var password = user.Length > 1 ? Uri.UnescapeDataString(user[1]) : "";
        var port = uri.Port > 0 ? uri.Port : 5432;
        return $"Host={uri.Host};Port={port};Database={uri.AbsolutePath.TrimStart('/')};" +
               $"Username={Uri.UnescapeDataString(user[0])};Password={password};SSL Mode=Require;Trust Server Certificate=true";
    }
}
