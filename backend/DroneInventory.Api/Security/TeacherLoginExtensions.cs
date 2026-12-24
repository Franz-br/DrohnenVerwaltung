using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;

namespace DroneInventory.Api.Security;

public static class TeacherLoginExtensions
{
    public const string LoginRateLimit = "login";
    public const int LoginAttemptsPerMinute = 10;

    public static IServiceCollection AddTeacherLogin(this IServiceCollection services)
    {
        services.AddSingleton<TeacherPassword>();
        services.AddAuthorization();

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "drone-inventory";
                options.Cookie.HttpOnly = true;
                // Other sites cannot send this cookie, which also protects against CSRF.
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;
                // The frontend shows the login page itself, so the API answers without a redirect.
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
            });

        // shortcut: one limit for all clients, limit per client when the login is on the internet.
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddFixedWindowLimiter(LoginRateLimit, limiter =>
            {
                limiter.PermitLimit = LoginAttemptsPerMinute;
                limiter.Window = TimeSpan.FromMinutes(1);
            });
        });

        return services;
    }
}
