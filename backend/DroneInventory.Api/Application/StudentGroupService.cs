using DroneInventory.Api.Contracts;
using DroneInventory.Api.Data;
using DroneInventory.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace DroneInventory.Api.Application;

public class StudentGroupService(DroneInventoryDbContext db)
{
    public async Task<IReadOnlyList<StudentGroupResponse>> ListAsync(CancellationToken cancellationToken)
    {
        return await db.StudentGroups
            .OrderBy(group => group.Name)
            .Select(group => new StudentGroupResponse(group.Id, group.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<StudentGroupResponse> GetAsync(int id, CancellationToken cancellationToken) =>
        ToResponse(await FindAsync(id, cancellationToken));

    public async Task<StudentGroupResponse> CreateAsync(CreateStudentGroupRequest request, CancellationToken cancellationToken)
    {
        var group = new StudentGroup { Name = await ValidateNameAsync(request.Name, null, cancellationToken) };

        db.StudentGroups.Add(group);
        await SaveAsync(group.Name, cancellationToken);

        return ToResponse(group);
    }

    public async Task<StudentGroupResponse> UpdateAsync(
        int id,
        UpdateStudentGroupRequest request,
        CancellationToken cancellationToken)
    {
        var group = await FindAsync(id, cancellationToken);

        group.Name = await ValidateNameAsync(request.Name, id, cancellationToken);
        await SaveAsync(group.Name, cancellationToken);

        return ToResponse(group);
    }

    // Loans are kept permanently (REQ-010), so only a group that never had a loan can be deleted.
    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var group = await FindAsync(id, cancellationToken);

        if (await db.Loans.AnyAsync(loan => loan.StudentGroupId == id, cancellationToken))
        {
            throw HasLoans(group);
        }

        db.StudentGroups.Remove(group);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // The foreign key is the last line of defence, e.g. when a drone is loaned to the
            // group at the same moment.
            throw HasLoans(group);
        }
    }

    private async Task<StudentGroup> FindAsync(int id, CancellationToken cancellationToken) =>
        await db.StudentGroups.FindAsync([id], cancellationToken)
            ?? throw new NotFoundException($"No student group with id {id} exists.");

    // Returns the trimmed name. The group being updated may keep its own name.
    private async Task<string> ValidateNameAsync(string? input, int? ownId, CancellationToken cancellationToken)
    {
        var name = input?.Trim();

        if (string.IsNullOrEmpty(name))
        {
            throw new ValidationException("The student group name must not be empty.");
        }

        // The name column uses the NOCASE collation, so this comparison ignores case.
        if (await db.StudentGroups.AnyAsync(group => group.Name == name && group.Id != ownId, cancellationToken))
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

    private static StudentGroupResponse ToResponse(StudentGroup group) => new(group.Id, group.Name);

    private static ConflictException HasLoans(StudentGroup group) =>
        new($"The student group \"{group.Name}\" cannot be deleted because it has loans.");

    private static ConflictException NameTaken(string name) =>
        new($"A student group named \"{name}\" already exists.");
}
