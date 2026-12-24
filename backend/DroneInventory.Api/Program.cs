using System.Text.Json.Serialization;
using DroneInventory.Api.Application;
using DroneInventory.Api.Data;
using DroneInventory.Api.Endpoints;
using DroneInventory.Api.ErrorHandling;
using DroneInventory.Api.Security;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<DroneInventoryDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DroneInventory")));

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddScoped<DroneService>();
builder.Services.AddScoped<StudentGroupService>();
builder.Services.AddScoped<LoanService>();

// Enums such as DroneStatus are returned as strings (design D5).
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Reports unhealthy when the database cannot be reached.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<DroneInventoryDbContext>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

builder.Services.AddTeacherLogin();

var app = builder.Build();

app.Services.GetRequiredService<TeacherPassword>().EnsureConfigured();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// On by default in Development only. Elsewhere it is opt-in, so nobody changes a
// production schema by accident.
if (app.Configuration.GetValue("Database:MigrateOnStartup", app.Environment.IsDevelopment()))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<DroneInventoryDbContext>().Database.Migrate();
}

app.UseExceptionHandler();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealthChecks("/health");
app.MapAuthEndpoints();

app.MapDroneEndpoints();
app.MapStudentGroupEndpoints();
app.MapLoanEndpoints();

app.Run();

public partial class Program;
