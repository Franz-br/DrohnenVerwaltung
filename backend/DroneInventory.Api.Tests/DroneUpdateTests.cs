using System.Net;
using System.Net.Http.Json;
using DroneInventory.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DroneInventory.Api.Tests;

public sealed class DroneUpdateTests : IDisposable
{
    private readonly DroneInventoryApiFactory _factory = new();

    [Fact]
    public async Task Update_changes_name_and_description_and_keeps_the_derived_status()
    {
        var client = await CreateClientAsync();
        var id = await PostAsync(client, "/api/drones", new { name = "TELO-07", description = "old" });
        var group = await PostAsync(client, "/api/student-groups", new { name = "Group 3" });
        await PostAsync(client, "/api/loans", new { droneId = id, studentGroupId = group });

        var response = await client.PutAsJsonAsync($"/api/drones/{id}", new { name = " TELLO-07 ", description = "new" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var expected = new DroneDto(id, "TELLO-07", "new", "Loaned");
        Assert.Equal(expected, await response.Content.ReadFromJsonAsync<DroneDto>());
        Assert.Equal(expected, await client.GetFromJsonAsync<DroneDto>($"/api/drones/{id}"));
    }

    [Fact]
    public async Task Update_may_change_only_the_case_of_the_own_name()
    {
        var client = await CreateClientAsync();
        var id = await PostAsync(client, "/api/drones", new { name = "tello-07" });

        var response = await client.PutAsJsonAsync($"/api/drones/{id}", new { name = "TELLO-07" });

        Assert.Equal("TELLO-07", (await response.Content.ReadFromJsonAsync<DroneDto>())!.Name);
    }

    [Theory]
    [InlineData("  ", HttpStatusCode.BadRequest)]
    [InlineData("tello-02", HttpStatusCode.Conflict)]
    public async Task Update_rejects_an_empty_or_taken_name_and_changes_nothing(string name, HttpStatusCode expected)
    {
        var client = await CreateClientAsync();
        await PostAsync(client, "/api/drones", new { name = "TELLO-02" });
        var id = await PostAsync(client, "/api/drones", new { name = "TELLO-07" });

        var response = await client.PutAsJsonAsync($"/api/drones/{id}", new { name });

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("TELLO-07", (await client.GetFromJsonAsync<DroneDto>($"/api/drones/{id}"))!.Name);
    }

    [Fact]
    public async Task An_unknown_drone_is_not_found()
    {
        var client = await CreateClientAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/drones/99")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync("/api/drones/99", new { name = "X" })).StatusCode);
    }

    private async Task<HttpClient> CreateClientAsync()
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DroneInventoryDbContext>().Database.MigrateAsync();

        return _factory.CreateClient();
    }

    private static async Task<int> PostAsync(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<IdDto>())!.Id;
    }

    public void Dispose() => _factory.Dispose();

    private sealed record IdDto(int Id);

    private sealed record DroneDto(int Id, string Name, string Description, string Status);
}
