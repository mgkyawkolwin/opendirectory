using FluentValidation;
using Microsoft.Extensions.Logging;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Common;
using OpenDirectory.Domain.Exceptions;
using OpenDirectory.Application.Contracts.Api;

namespace OpenDirectory.Application.Services;

public sealed class UserService(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IValidator<UpdateProfileRequest> validator,
    ILogger<UserService> logger) : IUserService
{
    public async Task<UserDto> GetCurrentAsync(CancellationToken ct) => (await LoadAsync(ct)).ToDto();

    public async Task<UserDto> UpdateCurrentAsync(UpdateProfileRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var user = await LoadAsync(ct);
        user.DisplayName = request.DisplayName.Trim();
        user.AvatarUrl = request.AvatarUrl.NullIfBlank();
        user.PreferredLanguage = request.PreferredLanguage;

        unitOfWork.SetExpectedRowVersion(user, request.RowVersion);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Profile updated {UserId}", user.Id);
        return user.ToDto();
    }

    private async Task<Domain.Entities.User> LoadAsync(CancellationToken ct)
    {
        var id = currentUser.UserId ?? throw new UnauthorizedAppException(ErrorCodes.InvalidCredentials, "Authentication required.");
        return await users.GetByIdAsync(id, ct) ?? throw new NotFoundException(ErrorCodes.UserNotFound, "User not found.");
    }
}

public sealed class CatalogService(ICatalogRepository catalog) : ICatalogService
{
    public Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct) => catalog.GetCategoriesAsync(ct);

    public Task<IReadOnlyList<CountryDto>> GetCountriesAsync(CancellationToken ct) => catalog.GetCountriesAsync(ct);
}
