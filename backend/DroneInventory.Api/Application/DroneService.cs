using DroneInventory.Api.Contracts;
using DroneInventory.Api.Data;
using DroneInventory.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace DroneInventory.Api.Application;

public class DroneService(DroneInventoryDbContext db)
{
    private const string LikeEscape = "\\";

    public async Task<IReadOnlyList<DroneResponse>> ListAsync(
        string? search,
        DroneStatus? status,
        CancellationToken cancellationToken)
    {
        var drones = db.Drones.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            // LIKE ignores the case of ASCII letters in SQLite, Contains would not.
            var pattern = $"%{EscapeLike(search.Trim())}%";
            drones = drones.Where(drone =>
                EF.Functions.Like(drone.Name, pattern, LikeEscape)
                || EF.Functions.Like(drone.Description, pattern, LikeEscape));
        }

        if (status is not null)
        {
            var loaned = status == DroneStatus.Loaned;
            drones = drones.Where(drone =>
                db.Loans.Any(loan => loan.DroneId == drone.Id && loan.Status == LoanStatus.Active) == loaned);
        }

        // The status is derived from the active loan of a drone and never stored (design D1).
        return await drones
            .OrderBy(drone => drone.Name)
            .Select(drone => new DroneResponse(
                drone.Id,
                drone.Name,
                drone.Description,
                db.Loans.Any(loan => loan.DroneId == drone.Id && loan.Status == LoanStatus.Active)
                    ? DroneStatus.Loaned
                    : DroneStatus.Available))
            .ToListAsync(cancellationToken);
    }

    public async Task<DroneResponse> CreateAsync(CreateDroneRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim();

        if (string.IsNullOrEmpty(name))
        {
            throw new ValidationException("The drone name must not be empty.");
        }

        // The name column uses the NOCASE collation, so this comparison ignores case.
        if (await db.Drones.AnyAsync(drone => drone.Name == name, cancellationToken))
        {
            throw new ConflictException($"A drone named \"{name}\" already exists.");
        }

        var drone = new Drone
        {
            Name = name,
            Description = request.Description?.Trim() ?? ""
        };

        db.Drones.Add(drone);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // The unique index on the name is the last line of defence, e.g. for two
            // simultaneous requests with the same name.
            throw new ConflictException($"A drone named \"{name}\" already exists.");
        }

        // A new drone has no loans yet, so it is always available.
        return new DroneResponse(drone.Id, drone.Name, drone.Description, DroneStatus.Available);
    }

    // % and _ are wildcards in LIKE, but here they are ordinary characters of the search text.
    private static string EscapeLike(string text) =>
        text.Replace(LikeEscape, LikeEscape + LikeEscape)
            .Replace("%", LikeEscape + "%")
            .Replace("_", LikeEscape + "_");
}
