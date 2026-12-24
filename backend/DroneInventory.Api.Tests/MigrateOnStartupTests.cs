using DroneInventory.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DroneInventory.Api.Tests;

public class MigrateOnStartupTests
{
    [Fact]
    public async Task Migrations_are_not_applied_outside_development_by_default()
    {
        using var factory = new DroneInventoryApiFactory();

        Assert.NotEmpty(await PendingMigrationsAsync(factory.Services));
    }

    [Fact]
    public async Task Migrations_are_applied_when_the_setting_is_on()
    {
        using var factory = new DroneInventoryApiFactory();
        using var migrating = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("Database:MigrateOnStartup", "true"));

        Assert.Empty(await PendingMigrationsAsync(migrating.Services));
    }

    private static async Task<IEnumerable<string>> PendingMigrationsAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DroneInventoryDbContext>();
        return await db.Database.GetPendingMigrationsAsync();
    }
}
