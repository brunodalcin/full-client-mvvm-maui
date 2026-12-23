using ClientHub.App.Core.Api;
using ClientHub.App.Core.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace ClientHub.App.Core;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the API client and the view models. The caller still has to provide the services in
    /// <c>ClientHub.App.Core.Platform</c>.
    /// </summary>
    public static IServiceCollection AddAppCore(this IServiceCollection services, Uri apiAddress)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IClientHubApi, HttpClientHubApi>();
        services
            .AddHttpClient(HttpClientHubApi.HttpClientName, http =>
            {
                http.BaseAddress = apiAddress;
                http.Timeout = Timeout.InfiniteTimeSpan; // Each attempt has its own limit below.
            })
            .AddResilienceHandler("reads", pipeline =>
            {
                // Only reads are repeated. Repeating a write whose answer was lost could register it twice.
                var retry = new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = 2,
                    Delay = TimeSpan.FromMilliseconds(300),
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                };
                retry.DisableForUnsafeHttpMethods();
                pipeline.AddRetry(retry).AddTimeout(TimeSpan.FromSeconds(15));
            });

        services.AddTransient<LoginViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<ClientListViewModel>();
        services.AddTransient<ClientDetailViewModel>();
        services.AddTransient<ClientFormViewModel>();
        services.AddTransient<ImportViewModel>();
        return services;
    }
}
