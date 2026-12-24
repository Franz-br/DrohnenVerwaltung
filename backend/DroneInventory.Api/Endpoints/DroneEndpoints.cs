using DroneInventory.Api.Application;
using DroneInventory.Api.Contracts;
using DroneInventory.Api.Domain;

namespace DroneInventory.Api.Endpoints;

public static class DroneEndpoints
{
    public static IEndpointRouteBuilder MapDroneEndpoints(this IEndpointRouteBuilder app)
    {
        var drones = app.MapGroup("/api/drones").RequireAuthorization();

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

        drones.MapGet("/{id:int}", async (int id, DroneService service, CancellationToken cancellationToken) =>
            Results.Ok(await service.GetAsync(id, cancellationToken)));

        drones.MapPut("/{id:int}", async (
            int id,
            UpdateDroneRequest request,
            DroneService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.UpdateAsync(id, request, cancellationToken)));

        drones.MapDelete("/{id:int}", async (int id, DroneService service, CancellationToken cancellationToken) =>
        {
            await service.DeleteAsync(id, cancellationToken);

            return Results.NoContent();
        });

        return app;
    }
}
