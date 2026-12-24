using System.Net;
using DroneInventory.Api.Data;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DroneInventory.Api.Tests;

public class HealthCheckTests
{
    [Fact]
    public async Task Health_is_ok_when_the_database_can_be_reached()
    {
        using var factory = new DroneInventoryApiFactory();

        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Health_is_unavailable_when_the_database_cannot_be_reached()
    {
        using var factory = new DroneInventoryApiFactory();
        using var broken = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<DroneInventoryDbContext>>();
            services.RemoveAll<DroneInventoryDbContext>();
            services.AddDbContext<DroneInventoryDbContext>(options =>
                options.UseSqlite("Data Source=/does-not-exist/drone-inventory.db;Mode=ReadOnly"));
        }));

        var response = await broken.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }
}
