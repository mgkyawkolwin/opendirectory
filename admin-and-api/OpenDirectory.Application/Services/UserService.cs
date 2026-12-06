using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Common;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Domain.Exceptions;
using OpenDirectory.Application.Contracts.Api;

namespace OpenDirectory.Application.Services;

public sealed class UserService(
    IUserRepository users,
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IObjectStorageUrlSigner urlSigner,
    IValidator<UpdateProfileRequest> validator,
    IValidator<SubmitVerificationRequest> verificationValidator,
    ILogger<UserService> logger) : IUserService
{
    public async Task<UserDto> GetCurrentAsync(CancellationToken ct) => (await LoadAsync(ct)).ToDto(urlSigner);

    public async Task<UserDto> UpdateCurrentAsync(UpdateProfileRequest request, CancellationToken ct)
    {
        // Clients echo the (signed) avatar URL back; keep only the stored object name.
        request = request with { AvatarUrl = urlSigner.ToObjectName(request.AvatarUrl) };
        await validator.ValidateAndThrowAsync(request, ct);

        var user = await LoadAsync(ct);
        user.DisplayName = request.DisplayName.Trim();
        user.AvatarUrl = request.AvatarUrl;
        user.Phone = request.Phone.NullIfBlank();
        user.Address = request.Address.NullIfBlank();
        user.State = request.State.NullIfBlank();
        user.City = request.City.NullIfBlank();
        user.CountryCode = request.CountryCode.NormalizeCountryCode();
        user.PreferredLanguage = request.PreferredLanguage;
        await ApplyEmailAsync(user, request.Email, ct);

        unitOfWork.SetExpectedRowVersion(user, request.RowVersion);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Profile updated {UserId}", user.Id);
        return user.ToDto(urlSigner);
    }

    public async Task<UserDto> SubmitVerificationAsync(SubmitVerificationRequest request, CancellationToken ct)
    {
        request = request with
        {
            IdFrontImageUrl = urlSigner.ToObjectName(request.IdFrontImageUrl) ?? string.Empty,
            IdBackImageUrl = urlSigner.ToObjectName(request.IdBackImageUrl) ?? string.Empty
        };
        await verificationValidator.ValidateAndThrowAsync(request, ct);

        var user = await LoadAsync(ct);
        if (user.VerificationStatus is VerificationStatus.Pending or VerificationStatus.Verified)
            throw new BusinessRuleException(ErrorCodes.VerificationNotAllowed, "Your account is already verified or awaiting review.");

        var phone = request.Phone.NullIfBlank() ?? user.Phone.NullIfBlank();
        var email = request.Email.NullIfBlank() ?? user.Email.NullIfBlank();
        if (phone is null && email is null)
            throw new ValidationException([new ValidationFailure(nameof(request.Phone), "Provide a phone number or an email address.")]);

        user.Phone = phone;
        await ApplyEmailAsync(user, email, ct);
        user.IdFrontImageUrl = request.IdFrontImageUrl;
        user.IdBackImageUrl = request.IdBackImageUrl;
        user.VerificationStatus = VerificationStatus.Pending;
        user.VerificationNote = null;
        notifications.Add(NotificationFactory.VerificationSubmitted(user));
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Verification requested {UserId}", user.Id);
        return user.ToDto(urlSigner);
    }

    private async Task ApplyEmailAsync(Domain.Entities.User user, string? requested, CancellationToken ct)
    {
        var email = requested.NullIfBlank()?.ToLowerInvariant() ?? string.Empty;
        if (email == user.Email) return;

        if (email.Length > 0 && await users.GetByEmailAsync(email, ct) is { } other && other.Id != user.Id)
            throw new ConflictException(ErrorCodes.EmailTaken, "An account with this email already exists.");
        user.Email = email;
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
