using FluentValidation;
using WeddingPlanner.Application.Common;
using WeddingPlanner.Domain.Weddings;

namespace WeddingPlanner.Application.Weddings;

/// <summary>Wedding use cases for the signed-in user.</summary>
public sealed class WeddingService(
    IValidator<CreateWeddingRequest> createValidator,
    IWeddingRepository repository,
    TimeProvider timeProvider)
{
    /// <summary>Creates a wedding with the user as its Owner.</summary>
    public async Task<Result<WeddingResponse>> CreateAsync(
        Guid userId, CreateWeddingRequest request, CancellationToken cancellationToken)
    {
        var validation = await createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        var wedding = Wedding.Create(
            request.Name,
            request.WeddingDate,
            request.TotalBudget,
            userId,
            timeProvider.GetUtcNow().UtcDateTime);

        repository.Add(wedding);
        await repository.SaveChangesAsync(cancellationToken);

        return ToResponse(wedding, userId);
    }

    /// <summary>The weddings the user is a member of: soonest date first, undated ones last, then by name.</summary>
    public async Task<IReadOnlyList<WeddingSummaryResponse>> ListMineAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        var weddings = await repository.ListForMemberAsync(userId, cancellationToken);

        return weddings
            .OrderBy(w => w.WeddingDate is null)
            .ThenBy(w => w.WeddingDate)
            .ThenBy(w => w.Name, StringComparer.OrdinalIgnoreCase)
            .Select(w => new WeddingSummaryResponse(w.Id, w.Name, w.WeddingDate, RoleOf(w, userId)))
            .ToList();
    }

    /// <summary>The wedding, or <see cref="WeddingErrors.NotFound"/> if it does not exist or the user is not a member.</summary>
    public async Task<Result<WeddingResponse>> GetByIdAsync(
        Guid weddingId, Guid userId, CancellationToken cancellationToken)
    {
        var wedding = await repository.GetForMemberAsync(weddingId, userId, cancellationToken);

        return wedding is null ? WeddingErrors.NotFound : ToResponse(wedding, userId);
    }

    private static WeddingResponse ToResponse(Wedding wedding, Guid userId) =>
        new(wedding.Id, wedding.Name, wedding.WeddingDate, wedding.TotalBudget, wedding.CreatedAtUtc, RoleOf(wedding, userId));

    // The repository only returns weddings the user is a member of, so the member is always there.
    private static WeddingRole RoleOf(Wedding wedding, Guid userId) =>
        wedding.Members.Single(m => m.UserId == userId).Role;
}
