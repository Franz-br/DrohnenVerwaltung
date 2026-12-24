using System.Net;
using System.Net.Http.Json;
using DroneInventory.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DroneInventory.Api.Tests;

public sealed class DroneSearchTests : IDisposable
{
    private readonly DroneInventoryApiFactory _factory = new();

    [Theory]
    [InlineData("search=tello", "TELLO-02", "TELLO-07")]
    [InlineData("search=RESERVE", "TELLO-02")]
    [InlineData("search=%20mavic%20", "Mavic_1")]
    [InlineData("search=_", "Mavic_1")]
    [InlineData("search=%25")]
    [InlineData("search=", "Mavic_1", "TELLO-02", "TELLO-07")]
    [InlineData("status=Loaned", "TELLO-07")]
    [InlineData("status=Available", "Mavic_1", "TELLO-02")]
    [InlineData("search=tello&status=Available", "TELLO-02")]
    public async Task List_returns_only_matching_drones(string query, params string[] expected)
    {
        var client = await CreateClientWithDronesAsync();

        var drones = await client.GetFromJsonAsync<List<DroneDto>>($"/api/drones?{query}");

        Assert.Equal(expected, drones!.Select(drone => drone.Name));
    }

    [Fact]
    public async Task List_rejects_an_unknown_status()
    {
        var client = await CreateClientWithDronesAsync();

        var response = await client.GetAsync("/api/drones?status=Broken");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<HttpClient> CreateClientWithDronesAsync()
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DroneInventoryDbContext>().Database.MigrateAsync();

        var client = _factory.CreateClient();
        await PostAsync(client, "/api/drones", new { name = "TELLO-02", description = "reserve" });
        await PostAsync(client, "/api/drones", new { name = "Mavic_1", description = "" });
        var loaned = await PostAsync(client, "/api/drones", new { name = "TELLO-07", description = "" });
        var group = await PostAsync(client, "/api/student-groups", new { name = "Group 3" });
        await PostAsync(client, "/api/loans", new { droneId = loaned, studentGroupId = group });
        return client;
    }

    private static async Task<int> PostAsync(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<IdDto>())!.Id;
    }

    public void Dispose() => _factory.Dispose();

    private sealed record IdDto(int Id);

    private sealed record DroneDto(string Name);
}
