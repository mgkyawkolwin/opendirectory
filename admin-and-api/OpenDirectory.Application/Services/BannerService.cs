using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Common;
using OpenDirectory.Application.Contracts.Admin;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Exceptions;

namespace OpenDirectory.Application.Services;

public sealed class BannerService(
    IBannerRepository banners,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IObjectStorageUrlSigner urlSigner) : IBannerService
{
    public Task<IReadOnlyList<BannerDto>> GetActiveAsync(CancellationToken ct) => banners.GetActiveAsync(ct);

    public Task<IReadOnlyList<AdminBannerDto>> GetAllAsync(CancellationToken ct)
    {
        RequireAdmin();
        return banners.GetAllAsync(ct);
    }

    public async Task<AdminBannerDto> CreateAsync(AdminBannerUpsertRequest request, CancellationToken ct)
    {
        RequireAdmin();
        var entry = new BannerEntry
        {
            Title = request.Title.NullIfBlank(),
            ImageObjectNames = ObjectNames(request.ImageObjectNames),
            IsActive = request.IsActive,
            SortOrder = request.SortOrder
        };
        banners.Add(entry);
        await unitOfWork.SaveChangesAsync(ct);
        return await FindAsync(entry.Id, ct);
    }

    public async Task<AdminBannerDto> UpdateAsync(string id, AdminBannerUpsertRequest request, CancellationToken ct)
    {
        RequireAdmin();
        var entry = await banners.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(ErrorCodes.BusinessNotFound, "Banner not found.");
        unitOfWork.SetExpectedRowVersion(entry, request.RowVersion);
        entry.Title = request.Title.NullIfBlank();
        entry.ImageObjectNames = ObjectNames(request.ImageObjectNames);
        entry.IsActive = request.IsActive;
        entry.SortOrder = request.SortOrder;
        await unitOfWork.SaveChangesAsync(ct);
        return await FindAsync(entry.Id, ct);
    }

    public async Task DeleteAsync(string id, CancellationToken ct)
    {
        RequireAdmin();
        var entry = await banners.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(ErrorCodes.BusinessNotFound, "Banner not found.");
        banners.Remove(entry);
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<AdminBannerDto> FindAsync(string id, CancellationToken ct)
    {
        var items = await banners.GetAllAsync(ct);
        return items.FirstOrDefault(b => b.Id == id)
            ?? throw new NotFoundException(ErrorCodes.BusinessNotFound, "Banner not found.");
    }

    private List<string> ObjectNames(List<string> values) => values
        .Select(urlSigner.ToObjectName)
        .Where(value => !string.IsNullOrWhiteSpace(value))
        .Cast<string>()
        .Distinct(StringComparer.Ordinal)
        .ToList();

    private void RequireAdmin()
    {
        if (currentUser.UserId is null)
            throw new UnauthorizedAppException(ErrorCodes.InvalidCredentials, "Authentication required.");
        if (!currentUser.IsAdmin)
            throw new ForbiddenException(ErrorCodes.AdminRequired, "Administrator access is required.");
    }
}
