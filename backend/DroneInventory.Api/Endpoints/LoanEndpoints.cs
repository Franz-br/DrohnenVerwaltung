using System.Globalization;
using DroneInventory.Api.Application;
using DroneInventory.Api.Contracts;
using DroneInventory.Api.Domain;

namespace DroneInventory.Api.Endpoints;

public static class LoanEndpoints
{
    public static IEndpointRouteBuilder MapLoanEndpoints(this IEndpointRouteBuilder app)
    {
        var loans = app.MapGroup("/api/loans").RequireAuthorization();

        // GET /api/loans?status=Active lists the active loans (REQ-007),
        // GET /api/loans?status=Returned the loan history (REQ-010).
        // There is deliberately no DELETE route: returned loans are never deleted.
        // With ?page=1&pageSize=20 one page is returned, and X-Total-Count holds the number of all loans.
        loans.MapGet("", async (
            LoanStatus status,
            int? page,
            int? pageSize,
            LoanService service,
            HttpResponse response,
            CancellationToken cancellationToken) =>
        {
            var result = await service.ListAsync(status, page, pageSize, cancellationToken);

            if (page is not null)
            {
                response.Headers["X-Total-Count"] =
                    (await service.CountAsync(status, cancellationToken)).ToString(CultureInfo.InvariantCulture);
            }

            return Results.Ok(result);
        });

        loans.MapPost("", async (
            CreateLoanRequest request,
            LoanService service,
            CancellationToken cancellationToken) =>
        {
            var loan = await service.CreateAsync(request, cancellationToken);

            return Results.Created($"/api/loans/{loan.Id}", loan);
        });

        // The return date is set by the backend, so the request has no body (REQ-009).
        loans.MapPost("/{id:int}/return", async (int id, LoanService service, CancellationToken cancellationToken) =>
            Results.Ok(await service.ReturnAsync(id, cancellationToken)));

        return app;
    }
}
