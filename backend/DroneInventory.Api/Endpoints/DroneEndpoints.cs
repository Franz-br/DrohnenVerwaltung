using DroneInventory.Api.Application;
using DroneInventory.Api.Contracts;
using DroneInventory.Api.Domain;

namespace DroneInventory.Api.Endpoints;

public static class DroneEndpoints
{
    public static IEndpointRouteBuilder MapDroneEndpoints(this IEndpointRouteBuilder app)
    {
        var drones = app.MapGroup("/api/drones");

        // Both filters are optional: GET /api/drones?search=tello&status=Available
        drones.MapGet("", async (
            string? search,
            DroneStatus? status,
            DroneService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.ListAsync(search, status, cancellationToken)));

        drones.MapPost("", async (
            CreateDroneRequest request,
            DroneService service,
            CancellationToken cancellationToken) =>
        {
            var drone = await service.CreateAsync(request, cancellationToken);

            return Results.Created($"/api/drones/{drone.Id}", drone);
        });

        return app;
    }
}
