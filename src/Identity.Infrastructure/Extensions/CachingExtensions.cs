using Identity.Application.Contracts.Cache;
using Identity.Application.Contracts.RateLimiting;
using Identity.Infrastructure.Caching;
using Identity.Infrastructure.RateLimiting;
using Identity.Infrastructure.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Identity.Infrastructure.Extensions;

internal static class CachingExtensions
{
    internal static void AddValkey(this IServiceCollection services)
    {
        services.AddStackExchangeRedisCache(options =>
        {
            var serviceProvider = services.BuildServiceProvider();
            var valkeySettings = serviceProvider.GetRequiredService<IOptions<ValkeySettings>>().Value;

            options.ConfigurationOptions = valkeySettings.ToConfigurationOptions();
            options.InstanceName = "Cendrite.Identity.API_";
        });

        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var valkeySettings = sp.GetRequiredService<IOptions<ValkeySettings>>().Value;
            return ConnectionMultiplexer.Connect(valkeySettings.ToConfigurationOptions());
        });

        services.AddHybridCache();

        services.AddCacheServices();
    }

    private static void AddCacheServices(this IServiceCollection services)
    {
        services.AddSingleton<IValkeyCacheService, ValkeyCacheService>();
        services.AddScoped<INonceCacheService, NonceCacheService>();
        services.AddScoped<ISignupChallengeCache, SignupChallengeCache>();
        services.AddScoped<IRecoveryChallengeCache, RecoveryChallengeCache>();
        services.AddScoped<IDeviceLinkCache, DeviceLinkCache>();
        services.AddSingleton<IRateLimiter, RedisSlidingWindowRateLimiter>();
    }
}
