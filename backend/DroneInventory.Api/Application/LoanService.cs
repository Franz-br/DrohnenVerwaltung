using DroneInventory.Api.Contracts;
using DroneInventory.Api.Data;
using DroneInventory.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace DroneInventory.Api.Application;

public class LoanService(DroneInventoryDbContext db, TimeProvider timeProvider)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public Task<int> CountAsync(LoanStatus status, CancellationToken cancellationToken) =>
        db.Loans.CountAsync(loan => loan.Status == status, cancellationToken);

    // Without a page all loans are returned.
    public async Task<IReadOnlyList<LoanResponse>> ListAsync(
        LoanStatus status,
        int? page,
        int? pageSize,
        CancellationToken cancellationToken)
    {
        var loans = Query(status);

        if (page is null)
        {
            return pageSize is null
                ? await loans.ToListAsync(cancellationToken)
                : throw new ValidationException("The page size can only be used together with a page.");
        }

        var size = pageSize ?? DefaultPageSize;

        if (size is < 1 or > MaxPageSize)
        {
            throw new ValidationException($"The page size must be between 1 and {MaxPageSize}.");
        }

        // The upper limit keeps the number of skipped loans inside the range of an int.
        if (page < 1 || page > int.MaxValue / size)
        {
            throw new ValidationException("The page is out of range. The first page is 1.");
        }

        return await loans.Skip((page.Value - 1) * size).Take(size).ToListAsync(cancellationToken);
    }

    private IQueryable<LoanResponse> Query(LoanStatus status) =>
        from loan in db.Loans
        join drone in db.Drones on loan.DroneId equals drone.Id
        join studentGroup in db.StudentGroups on loan.StudentGroupId equals studentGroup.Id
        where loan.Status == status
        // The id makes the order unique, so no loan shows up on two pages.
        orderby loan.LoanDate, drone.Name, loan.Id
        select new LoanResponse(
            loan.Id,
            drone.Id,
            drone.Name,
            studentGroup.Id,
            studentGroup.Name,
            loan.LoanDate,
            loan.ReturnDate,
            loan.Status,
            loan.Items.Where(item => item.Type == LoanItemType.Battery).Sum(item => item.Quantity),
            loan.Items.Where(item => item.Type == LoanItemType.Propeller).Sum(item => item.Quantity));

    public async Task<LoanResponse> CreateAsync(CreateLoanRequest request, CancellationToken cancellationToken)
    {
        var drone = await db.Drones.FindAsync([request.DroneId], cancellationToken)
            ?? throw new NotFoundException($"No drone with id {request.DroneId} exists.");

        var group = await db.StudentGroups.FindAsync([request.StudentGroupId], cancellationToken)
            ?? throw new NotFoundException($"No student group with id {request.StudentGroupId} exists.");

        if (await db.Loans.AnyAsync(l => l.DroneId == drone.Id && l.Status == LoanStatus.Active, cancellationToken))
        {
            throw new ConflictException($"The drone \"{drone.Name}\" already has an active loan.");
        }

        var items = (request.Items ?? []).Select(item => (item.Type, item.Quantity));
        var loan = Loan.Create(drone.Id, group.Id, items, timeProvider.GetUtcNow().UtcDateTime);

        db.Loans.Add(loan);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // The filtered unique index on active loans is the last line of defence, e.g. for
            // two simultaneous requests for the same drone (design D3).
            throw new ConflictException($"The drone \"{drone.Name}\" already has an active loan.");
        }

        return ToResponse(loan, drone, group);
    }

    public async Task<LoanResponse> ReturnAsync(int id, CancellationToken cancellationToken)
    {
        var loan = await db.Loans.Include(l => l.Items).SingleOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException($"No loan with id {id} exists.");

        loan.Return(timeProvider.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(cancellationToken);

        var drone = await db.Drones.SingleAsync(d => d.Id == loan.DroneId, cancellationToken);
        var group = await db.StudentGroups.SingleAsync(g => g.Id == loan.StudentGroupId, cancellationToken);

        return ToResponse(loan, drone, group);
    }

    private static LoanResponse ToResponse(Loan loan, Drone drone, StudentGroup group) =>
        new(
            loan.Id,
            drone.Id,
            drone.Name,
            group.Id,
            group.Name,
            loan.LoanDate,
            loan.ReturnDate,
            loan.Status,
            loan.QuantityOf(LoanItemType.Battery),
            loan.QuantityOf(LoanItemType.Propeller));
}
