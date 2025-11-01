using AlertGateway.Api.v1.Options;
using AlertGateway.Api.v1.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AlertGateway.Api.v1.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAlertGatewayServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<TelegramOptions>(configuration.GetSection("Telegram"));
        services.Configure<DedupOptions>(configuration.GetSection("Dedup"));

        services.AddSingleton<DispatchQueue>();
        services.AddSingleton<IDedupStore, MemoryDedupStore>();
        services.AddScoped<IProjectAuthService, ProjectAuthService>();
        services.AddScoped<IRouteService, RouteService>();
        services.AddScoped<IEventProcessor, EventProcessor>();
        services.AddSingleton<TelegramSender>();
        services.AddHostedService<DispatcherService>();

        services.AddHttpClient("tg", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        })
        .ConfigurePrimaryHttpMessageHandler(() => new System.Net.Http.SocketsHttpHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.All,
            SslOptions = new System.Net.Security.SslClientAuthenticationOptions
            {
                EnabledSslProtocols = System.Security.Authentication.SslProtocols.Tls12
            }
        });

        return services;
    }
}

