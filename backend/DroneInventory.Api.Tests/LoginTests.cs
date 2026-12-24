using System.Net;
using System.Net.Http.Json;
using DroneInventory.Api.Data;
using DroneInventory.Api.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DroneInventory.Api.Tests;

public sealed class LoginTests : IDisposable
{
    private readonly DroneInventoryApiFactory _factory = new() { LogInClients = false };

    [Theory]
    [InlineData("GET", "/api/drones")]
    [InlineData("GET", "/api/drones/1")]
    [InlineData("POST", "/api/drones")]
    [InlineData("PUT", "/api/drones/1")]
    [InlineData("DELETE", "/api/drones/1")]
    [InlineData("GET", "/api/student-groups")]
    [InlineData("DELETE", "/api/student-groups/1")]
    [InlineData("GET", "/api/loans?status=Active")]
    [InlineData("POST", "/api/loans/1/return")]
    public async Task Without_a_login_every_feature_is_unauthorized(string method, string url)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method is "POST" or "PUT")
        {
            request.Content = JsonContent.Create(new { name = "TELLO-07" });
        }

        var response = await _factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_opens_the_api_until_the_logout()
    {
        await MigrateAsync();
        var client = _factory.CreateClient();

        var login = await LogInAsync(client, DroneInventoryApiFactory.Password);

        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/drones")).StatusCode);

        await client.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/drones")).StatusCode);
    }

    [Theory]
    [InlineData("wrong")]
    [InlineData("")]
    [InlineData(null)]
    public async Task A_wrong_password_is_rejected(string? password)
    {
        var client = _factory.CreateClient();

        var response = await LogInAsync(client, password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("The password is wrong.", await response.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/drones")).StatusCode);
    }

    [Fact]
    public async Task Too_many_attempts_are_blocked()
    {
        var client = _factory.CreateClient();
        for (var i = 0; i < TeacherLoginExtensions.LoginAttemptsPerMinute; i++)
        {
            await LogInAsync(client, "wrong");
        }

        var response = await LogInAsync(client, DroneInventoryApiFactory.Password);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public void The_api_does_not_start_without_a_password()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.UseSetting("Auth:Password", ""));

        var error = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("Auth__Password", error.Message);
    }

    [Fact]
    public async Task The_health_check_needs_no_login()
    {
        Assert.Equal(HttpStatusCode.OK, (await _factory.CreateClient().GetAsync("/health")).StatusCode);
    }

    private static Task<HttpResponseMessage> LogInAsync(HttpClient client, string? password) =>
        client.PostAsJsonAsync("/api/auth/login", new { password });

    private async Task MigrateAsync()
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DroneInventoryDbContext>().Database.MigrateAsync();
    }

    public void Dispose() => _factory.Dispose();
}
