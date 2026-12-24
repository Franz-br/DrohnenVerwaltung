using System.Security.Claims;
using DroneInventory.Api.Contracts;
using DroneInventory.Api.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace DroneInventory.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth");

        auth.MapPost("/login", async (LoginRequest request, TeacherPassword password, HttpContext context) =>
        {
            if (!password.Matches(request.Password))
            {
                return Results.Problem(
                    title: "Unauthorized",
                    detail: "The password is wrong.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var identity = new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, "teacher")],
                CookieAuthenticationDefaults.AuthenticationScheme);
            await context.SignInAsync(new ClaimsPrincipal(identity));

            return Results.NoContent();
        }).RequireRateLimiting(TeacherLoginExtensions.LoginRateLimit);

        auth.MapPost("/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync();

            return Results.NoContent();
        });

        return app;
    }
}
