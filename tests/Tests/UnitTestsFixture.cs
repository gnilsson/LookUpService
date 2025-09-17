using API.DistributedCaching;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Tests;

public sealed class UnitTestsFixture : IAsyncLifetime
{
    public CacheDbContext DbContext { get; private set; }
    public IServiceProvider ServiceProvider { get; private set; }

    public UnitTestsFixture()
    {
        var services = new ServiceCollection();
        services.AddDbContextPool<CacheDbContext>(options =>
        {
            options.UseInMemoryDatabase("testing");
        });

        ServiceProvider = services.BuildServiceProvider();
        DbContext = ServiceProvider.GetRequiredService<CacheDbContext>();
    }

    public async Task InitializeAsync()
    {
        await DbContext.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await DbContext.DisposeAsync();
    }
}
