using System.Net;
using System.Net.Http.Json;
using DroneInventory.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DroneInventory.Api.Tests;

public sealed class StudentGroupUpdateTests : IDisposable
{
    private readonly DroneInventoryApiFactory _factory = new();

    [Theory]
    [InlineData(" Group 4 ", "Group 4")]
    [InlineData("GROUP 3", "GROUP 3")]
    public async Task Update_renames_the_group(string name, string expected)
    {
        var client = await CreateClientAsync();
        var id = await PostAsync(client, new { name = "Group 3" });

        var response = await client.PutAsJsonAsync($"/api/student-groups/{id}", new { name });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new GroupDto(id, expected), await response.Content.ReadFromJsonAsync<GroupDto>());
        Assert.Equal(new GroupDto(id, expected), await client.GetFromJsonAsync<GroupDto>($"/api/student-groups/{id}"));
    }

    [Theory]
    [InlineData("  ", HttpStatusCode.BadRequest)]
    [InlineData("group 1", HttpStatusCode.Conflict)]
    public async Task Update_rejects_an_empty_or_taken_name_and_changes_nothing(string name, HttpStatusCode expected)
    {
        var client = await CreateClientAsync();
        await PostAsync(client, new { name = "Group 1" });
        var id = await PostAsync(client, new { name = "Group 3" });

        var response = await client.PutAsJsonAsync($"/api/student-groups/{id}", new { name });

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("Group 3", (await client.GetFromJsonAsync<GroupDto>($"/api/student-groups/{id}"))!.Name);
    }

    [Fact]
    public async Task An_unknown_group_is_not_found()
    {
        var client = await CreateClientAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/student-groups/99")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.PutAsJsonAsync("/api/student-groups/99", new { name = "X" })).StatusCode);
    }

    private async Task<HttpClient> CreateClientAsync()
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DroneInventoryDbContext>().Database.MigrateAsync();

        return _factory.CreateClient();
    }

    private static async Task<int> PostAsync(HttpClient client, object body)
    {
        var response = await client.PostAsJsonAsync("/api/student-groups", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GroupDto>())!.Id;
    }

    public void Dispose() => _factory.Dispose();

    private sealed record GroupDto(int Id, string Name);
}
