using API.DistributedCaching;
using API.Endpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace API.ServiceConfiguration;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddEndpoints(this IServiceCollection services)
    {
        services.AddScoped<GetCreditDataBySsn.Endpoint>();

        return services;
    }

    public static IServiceCollection AddDistributedCache(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IDistributedCache, SQLiteDistributedCache>();
        services.AddDbContextPool<CacheDbContext>(options =>
        {
            options.UseSqlite(configuration.GetConnectionString("CacheDb"));
        }, poolSize: 32);

        return services;
    }
}
