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

        return await ToResponses(drones.OrderBy(drone => drone.Name)).ToListAsync(cancellationToken);
    }

    public async Task<DroneResponse> GetAsync(int id, CancellationToken cancellationToken) =>
        await ToResponses(db.Drones.Where(drone => drone.Id == id)).SingleOrDefaultAsync(cancellationToken)
            ?? throw NotFound(id);

    public async Task<DroneResponse> CreateAsync(CreateDroneRequest request, CancellationToken cancellationToken)
    {
        var drone = new Drone
        {
            Name = await ValidateNameAsync(request.Name, null, cancellationToken),
            Description = request.Description?.Trim() ?? ""
        };

        db.Drones.Add(drone);
        await SaveAsync(drone.Name, cancellationToken);

        // A new drone has no loans yet, so it is always available.
        return new DroneResponse(drone.Id, drone.Name, drone.Description, DroneStatus.Available);
    }

    public async Task<DroneResponse> UpdateAsync(
        int id,
        UpdateDroneRequest request,
        CancellationToken cancellationToken)
    {
        var drone = await db.Drones.FindAsync([id], cancellationToken) ?? throw NotFound(id);

        drone.Name = await ValidateNameAsync(request.Name, id, cancellationToken);
        drone.Description = request.Description?.Trim() ?? "";
        await SaveAsync(drone.Name, cancellationToken);

        return await GetAsync(id, cancellationToken);
    }

    // Loans are kept permanently (REQ-010), so only a drone that was never loaned can be deleted.
    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var drone = await db.Drones.FindAsync([id], cancellationToken) ?? throw NotFound(id);

        if (await db.Loans.AnyAsync(loan => loan.DroneId == id, cancellationToken))
        {
            throw HasLoans(drone);
        }

        db.Drones.Remove(drone);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // The foreign key is the last line of defence, e.g. when the drone is loaned
            // at the same moment.
            throw HasLoans(drone);
        }
    }

    // The status is derived from the active loan of a drone and never stored (design D1).
    private IQueryable<DroneResponse> ToResponses(IQueryable<Drone> drones) =>
        drones.Select(drone => new DroneResponse(
            drone.Id,
            drone.Name,
            drone.Description,
            db.Loans.Any(loan => loan.DroneId == drone.Id && loan.Status == LoanStatus.Active)
                ? DroneStatus.Loaned
                : DroneStatus.Available));

    // Returns the trimmed name. The drone being updated may keep its own name.
    private async Task<string> ValidateNameAsync(string? input, int? ownId, CancellationToken cancellationToken)
    {
        var name = input?.Trim();

        if (string.IsNullOrEmpty(name))
        {
            throw new ValidationException("The drone name must not be empty.");
        }

        // The name column uses the NOCASE collation, so this comparison ignores case.
        if (await db.Drones.AnyAsync(drone => drone.Name == name && drone.Id != ownId, cancellationToken))
        {
            throw NameTaken(name);
        }

        return name;
    }

    private async Task SaveAsync(string name, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // The unique index on the name is the last line of defence, e.g. for two
            // simultaneous requests with the same name.
            throw NameTaken(name);
        }
    }

    private static ConflictException NameTaken(string name) => new($"A drone named \"{name}\" already exists.");

    private static ConflictException HasLoans(Drone drone) =>
        new($"The drone \"{drone.Name}\" cannot be deleted because it has loans.");

    private static NotFoundException NotFound(int id) => new($"No drone with id {id} exists.");

    // % and _ are wildcards in LIKE, but here they are ordinary characters of the search text.
    private static string EscapeLike(string text) =>
        text.Replace(LikeEscape, LikeEscape + LikeEscape)
            .Replace("%", LikeEscape + "%")
            .Replace("_", LikeEscape + "_");
}
