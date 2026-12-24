using System.Net;
using System.Net.Http.Json;
using DroneInventory.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DroneInventory.Api.Tests;

public sealed class LoanPaginationTests : IDisposable
{
    private readonly DroneInventoryApiFactory _factory = new();

    [Fact]
    public async Task Pages_contain_every_loan_exactly_once_and_the_total_count()
    {
        var client = await CreateClientWithReturnedLoansAsync(5);
        var ids = new List<int>();

        foreach (var (page, expectedCount) in new[] { (1, 2), (2, 2), (3, 1), (4, 0) })
        {
            var response = await client.GetAsync($"/api/loans?status=Returned&page={page}&pageSize=2");
            response.EnsureSuccessStatusCode();
            Assert.Equal("5", Assert.Single(response.Headers.GetValues("X-Total-Count")));

            var loans = await response.Content.ReadFromJsonAsync<List<IdDto>>();
            Assert.Equal(expectedCount, loans!.Count);
            ids.AddRange(loans.Select(loan => loan.Id));
        }

        Assert.Equal(5, ids.Distinct().Count());
    }

    [Fact]
    public async Task Without_a_page_all_loans_are_returned()
    {
        var client = await CreateClientWithReturnedLoansAsync(3);

        var response = await client.GetAsync("/api/loans?status=Returned");

        Assert.Equal(3, (await response.Content.ReadFromJsonAsync<List<IdDto>>())!.Count);
        Assert.False(response.Headers.Contains("X-Total-Count"));
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("page=-1")]
    [InlineData("page=1&pageSize=0")]
    [InlineData("page=1&pageSize=101")]
    [InlineData("page=2147483647&pageSize=100")]
    [InlineData("pageSize=10")]
    public async Task Invalid_pages_are_rejected(string query)
    {
        var client = await CreateClientWithReturnedLoansAsync(0);

        var response = await client.GetAsync($"/api/loans?status=Returned&{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<HttpClient> CreateClientWithReturnedLoansAsync(int count)
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DroneInventoryDbContext>().Database.MigrateAsync();

        var client = _factory.CreateClient();
        var drone = await PostAsync(client, "/api/drones", new { name = "TELLO-07", description = "" });
        var group = await PostAsync(client, "/api/student-groups", new { name = "Group 3" });

        for (var i = 0; i < count; i++)
        {
            var loan = await PostAsync(client, "/api/loans", new { droneId = drone, studentGroupId = group });
            (await client.PostAsync($"/api/loans/{loan}/return", null)).EnsureSuccessStatusCode();
        }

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
}
