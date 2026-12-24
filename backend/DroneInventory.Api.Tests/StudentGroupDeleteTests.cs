using System.Net;
using System.Net.Http.Json;
using DroneInventory.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DroneInventory.Api.Tests;

public sealed class StudentGroupDeleteTests : IDisposable
{
    private readonly DroneInventoryApiFactory _factory = new();

    [Fact]
    public async Task Delete_removes_a_group_that_never_had_a_loan()
    {
        var client = await CreateClientAsync();
        var id = await PostAsync(client, "/api/student-groups", new { name = "Group 3" });

        var response = await client.DeleteAsync($"/api/student-groups/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/student-groups/{id}")).StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Delete_rejects_a_group_with_an_active_or_returned_loan(bool returned)
    {
        var client = await CreateClientAsync();
        var drone = await PostAsync(client, "/api/drones", new { name = "TELLO-07" });
        var id = await PostAsync(client, "/api/student-groups", new { name = "Group 3" });
        var loan = await PostAsync(client, "/api/loans", new { droneId = drone, studentGroupId = id });
        if (returned)
        {
            (await client.PostAsync($"/api/loans/{loan}/return", null)).EnsureSuccessStatusCode();
        }

        var response = await client.DeleteAsync($"/api/student-groups/{id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/student-groups/{id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_of_an_unknown_group_is_not_found()
    {
        var client = await CreateClientAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync("/api/student-groups/99")).StatusCode);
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
}
