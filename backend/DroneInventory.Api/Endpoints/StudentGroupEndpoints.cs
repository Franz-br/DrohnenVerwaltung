using DroneInventory.Api.Application;
using DroneInventory.Api.Contracts;

namespace DroneInventory.Api.Endpoints;

public static class StudentGroupEndpoints
{
    public static IEndpointRouteBuilder MapStudentGroupEndpoints(this IEndpointRouteBuilder app)
    {
        var groups = app.MapGroup("/api/student-groups").RequireAuthorization();

        groups.MapGet("", async (StudentGroupService service, CancellationToken cancellationToken) =>
            Results.Ok(await service.ListAsync(cancellationToken)));

        groups.MapPost("", async (
            CreateStudentGroupRequest request,
            StudentGroupService service,
            CancellationToken cancellationToken) =>
        {
            var group = await service.CreateAsync(request, cancellationToken);

            return Results.Created($"/api/student-groups/{group.Id}", group);
        });

        groups.MapGet("/{id:int}", async (int id, StudentGroupService service, CancellationToken cancellationToken) =>
            Results.Ok(await service.GetAsync(id, cancellationToken)));

        groups.MapPut("/{id:int}", async (
            int id,
            UpdateStudentGroupRequest request,
            StudentGroupService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.UpdateAsync(id, request, cancellationToken)));

        groups.MapDelete("/{id:int}", async (int id, StudentGroupService service, CancellationToken cancellationToken) =>
        {
            await service.DeleteAsync(id, cancellationToken);

            return Results.NoContent();
        });

        return app;
    }
}
