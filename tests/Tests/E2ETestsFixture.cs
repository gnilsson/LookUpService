using API.DistributedCaching;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Tests;

public sealed class E2ETestsFixture : IAsyncLifetime
{
    public HttpClient Client { get; private set; }
    public WebApplicationFactory<Program> Factory { get; private set; }

    public E2ETestsFixture()
    {
        Factory = InitializeFactory();

        Client = Factory.CreateClient();
    }

    private static WebApplicationFactory<Program> InitializeFactory()
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var cacheInvalidationDescriptor = services.SingleOrDefault(d => d.ImplementationType == typeof(CacheInvalidationService));
                if (cacheInvalidationDescriptor is not null)
                {
                    services.Remove(cacheInvalidationDescriptor);
                }

                var dbOptionsDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IDbContextOptionsConfiguration<CacheDbContext>));
                if (dbOptionsDescriptor is not null)
                {
                    services.Remove(dbOptionsDescriptor);
                }

                services.AddDbContextPool<CacheDbContext>(options =>
                {
                    options.UseInMemoryDatabase("InMemoryDbForTesting");
                });
            });
        });
    }

    public async Task InitializeAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CacheDbContext>();
        await db.Database.EnsureCreatedAsync();
    }

    public Task DisposeAsync()
    {
        Client.Dispose();
        Factory.Dispose();
        return Task.CompletedTask;
    }
}
