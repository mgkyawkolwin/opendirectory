using OpenDirectory.Domain.Enums;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;
using System.Net.Http.Headers;

namespace OpenDirectory.Presentation.Admin.Client.Api;

public interface IDashboardApi
{
    Task<DashboardDto> GetAsync(int days, CancellationToken ct = default);
}

public interface IAppInfoApi
{
    Task<AppVersionDto> GetVersionAsync(CancellationToken ct = default);
}

public interface IUsersApi
{
    Task<PagedResult<AdminUserDto>> ListAsync(string? search, bool? isActive, UserRole? role, int page, int pageSize, CancellationToken ct = default);
    Task<PagedResult<AdminUserDto>> ListVerificationsAsync(string? search, VerificationStatus status, int page, int pageSize, CancellationToken ct = default);
    Task<AdminUserDto> GetAsync(string id, CancellationToken ct = default);
    Task<AdminUserDto> CreateAsync(AdminCreateUserRequest request, CancellationToken ct = default);
    Task<AdminUserDto> UpdateAsync(string id, AdminUpdateUserRequest request, CancellationToken ct = default);
    Task ResetPasswordAsync(string id, AdminResetPasswordRequest request, CancellationToken ct = default);
    Task<AdminUserDto> ReviewVerificationAsync(string id, AdminReviewVerificationRequest request, CancellationToken ct = default);
}

public interface IClaimsApi
{
    Task<PagedResult<ClaimDto>> ListAsync(string? search, ClaimStatus? status, int page, int pageSize, CancellationToken ct = default);
    Task<ClaimDto> GetAsync(string id, CancellationToken ct = default);
    Task<ClaimDto> ReviewAsync(string id, AdminReviewClaimRequest request, CancellationToken ct = default);
}

public interface IBusinessesApi
{
    Task<PagedResult<BusinessSummaryDto>> ListAsync(string? search, BusinessStatus? status, string? categoryId, string? countryCode, int page, int pageSize, CancellationToken ct = default);
    Task<BusinessDetailDto> GetAsync(string id, CancellationToken ct = default);
    Task<BusinessDetailDto> CreateAsync(CreateBusinessRequest request, CancellationToken ct = default);
    Task<BusinessDetailDto> UpdateAsync(string id, UpdateBusinessRequest request, CancellationToken ct = default);
    Task<BusinessDetailDto> UpdateStatusAsync(string id, UpdateBusinessStatusRequest request, CancellationToken ct = default);
    Task<BusinessMediaUploadResponse> UploadMediaAsync(BusinessMediaKind kind, string fileName, string contentType, Stream content, CancellationToken ct = default);
    Task<MapLinkPreviewResponse> MapPreviewAsync(string mapLocationUrl, CancellationToken ct = default);
    Task DeleteAsync(string id, CancellationToken ct = default);
    Task<PagedResult<RatingDto>> RatingsAsync(string id, int page, int pageSize, CancellationToken ct = default);
}

public interface ICatalogApi
{
    Task<IReadOnlyList<CategoryDto>> CategoriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CountryDto>> CountriesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<AdminCategoryDto>> ManageCategoriesAsync(CancellationToken ct = default);
    Task<AdminCategoryDto> CreateCategoryAsync(AdminCategoryUpsertRequest request, CancellationToken ct = default);
    Task<AdminCategoryDto> UpdateCategoryAsync(string id, AdminCategoryUpsertRequest request, CancellationToken ct = default);
    Task DeleteCategoryAsync(string id, CancellationToken ct = default);

    Task<IReadOnlyList<AdminCountryDto>> ManageCountriesAsync(CancellationToken ct = default);
    Task<AdminCountryDto> CreateCountryAsync(AdminCountryUpsertRequest request, CancellationToken ct = default);
    Task<AdminCountryDto> UpdateCountryAsync(string id, AdminCountryUpsertRequest request, CancellationToken ct = default);
    Task DeleteCountryAsync(string id, CancellationToken ct = default);
}

public interface IActivityApi
{
    Task<PagedResult<ActivityLogDto>> ListAsync(string? search, string? platform, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct = default);
}

public interface ISupportMessagesApi
{
    Task<PagedResult<SupportMessageSummaryDto>> ListAsync(string? search, SupportMessageStatus? status, int page, int pageSize, CancellationToken ct = default);
    Task<SupportMessageDetailDto> OpenAsync(string id, CancellationToken ct = default);
    Task<SupportMessageDetailDto> ReplyAsync(string id, string message, CancellationToken ct = default);
}

public interface IRatingReportsApi
{
    Task<PagedResult<AdminRatingReportDto>> ListAsync(string? search, RatingReportStatus? status, int page, int pageSize, CancellationToken ct = default);
    Task<AdminRatingReportDto> UpdateAsync(string id, AdminUpdateRatingReportRequest request, CancellationToken ct = default);
}

public interface IBusinessReportsApi
{
    Task<PagedResult<AdminBusinessReportDto>> ListAsync(string? search, BusinessReportStatus? status, BusinessReportType? reportType, int page, int pageSize, CancellationToken ct = default);
    Task DeleteAsync(string id, CancellationToken ct = default);
    Task SetStatusAsync(string id, BusinessReportStatus status, CancellationToken ct = default);
    Task SetBusinessStatusAsync(string id, bool isActive, CancellationToken ct = default);
}

public interface IBannersApi
{
    Task<IReadOnlyList<AdminBannerDto>> ListAsync(CancellationToken ct = default);
    Task<AdminBannerDto> CreateAsync(AdminBannerUpsertRequest request, CancellationToken ct = default);
    Task<AdminBannerDto> UpdateAsync(string id, AdminBannerUpsertRequest request, CancellationToken ct = default);
    Task DeleteAsync(string id, CancellationToken ct = default);
}

public sealed class DashboardApi(GatewayClient client) : IDashboardApi
{
    public Task<DashboardDto> GetAsync(int days, CancellationToken ct = default) =>
        client.GetAsync<DashboardDto>($"dashboard?days={days}", ct);
}

public sealed class AppInfoApi(GatewayClient client) : IAppInfoApi
{
    public Task<AppVersionDto> GetVersionAsync(CancellationToken ct = default) =>
        client.GetAsync<AppVersionDto>("version", ct);
}

public sealed class UsersApi(GatewayClient client) : IUsersApi
{
    public Task<PagedResult<AdminUserDto>> ListAsync(string? search, bool? isActive, UserRole? role, int page, int pageSize, CancellationToken ct = default) =>
        client.GetAsync<PagedResult<AdminUserDto>>("users" + GatewayClient.Query(
            ("search", search), ("isActive", isActive), ("role", role), ("page", page), ("pageSize", pageSize)), ct);

    public Task<AdminUserDto> GetAsync(string id, CancellationToken ct = default) =>
        client.GetAsync<AdminUserDto>($"users/{id}", ct);

    public Task<PagedResult<AdminUserDto>> ListVerificationsAsync(string? search, VerificationStatus status, int page, int pageSize, CancellationToken ct = default) =>
        client.GetAsync<PagedResult<AdminUserDto>>("users" + GatewayClient.Query(
            ("search", search), ("verification", status), ("page", page), ("pageSize", pageSize)), ct);

    public Task<AdminUserDto> CreateAsync(AdminCreateUserRequest request, CancellationToken ct = default) =>
        client.PostAsync<AdminUserDto>("users", request, ct);

    public Task<AdminUserDto> UpdateAsync(string id, AdminUpdateUserRequest request, CancellationToken ct = default) =>
        client.PutAsync<AdminUserDto>($"users/{id}", request, ct);

    public Task ResetPasswordAsync(string id, AdminResetPasswordRequest request, CancellationToken ct = default) =>
        client.SendAsync(HttpMethod.Post, $"users/{id}/reset-password", request, ct);

    public Task<AdminUserDto> ReviewVerificationAsync(string id, AdminReviewVerificationRequest request, CancellationToken ct = default) =>
        client.PutAsync<AdminUserDto>($"users/{id}/verification", request, ct);
}

public sealed class ClaimsApi(GatewayClient client) : IClaimsApi
{
    public Task<PagedResult<ClaimDto>> ListAsync(string? search, ClaimStatus? status, int page, int pageSize, CancellationToken ct = default) =>
        client.GetAsync<PagedResult<ClaimDto>>("claims" + GatewayClient.Query(
            ("search", search), ("status", status), ("page", page), ("pageSize", pageSize)), ct);

    public Task<ClaimDto> GetAsync(string id, CancellationToken ct = default) =>
        client.GetAsync<ClaimDto>($"claims/{id}", ct);

    public Task<ClaimDto> ReviewAsync(string id, AdminReviewClaimRequest request, CancellationToken ct = default) =>
        client.PutAsync<ClaimDto>($"claims/{id}/review", request, ct);
}

public sealed class BusinessesApi(GatewayClient client) : IBusinessesApi
{
    public Task<PagedResult<BusinessSummaryDto>> ListAsync(string? search, BusinessStatus? status, string? categoryId, string? countryCode, int page, int pageSize, CancellationToken ct = default) =>
        client.GetAsync<PagedResult<BusinessSummaryDto>>("businesses" + GatewayClient.Query(
            ("search", search), ("status", status), ("categoryId", categoryId), ("countryCode", countryCode),
            ("page", page), ("pageSize", pageSize)), ct);

    public Task<BusinessDetailDto> GetAsync(string id, CancellationToken ct = default) =>
        client.GetAsync<BusinessDetailDto>($"businesses/{id}", ct);

    public Task<BusinessDetailDto> CreateAsync(CreateBusinessRequest request, CancellationToken ct = default) =>
        client.PostAsync<BusinessDetailDto>("businesses", request, ct);

    public Task<BusinessDetailDto> UpdateAsync(string id, UpdateBusinessRequest request, CancellationToken ct = default) =>
        client.PutAsync<BusinessDetailDto>($"businesses/{id}", request, ct);

    public Task<BusinessDetailDto> UpdateStatusAsync(string id, UpdateBusinessStatusRequest request, CancellationToken ct = default) =>
        client.PutAsync<BusinessDetailDto>($"businesses/{id}/status", request, ct);

    public async Task<BusinessMediaUploadResponse> UploadMediaAsync(BusinessMediaKind kind, string fileName, string contentType, Stream content, CancellationToken ct = default)
    {
        using var multipart = new MultipartFormDataContent();
        multipart.Add(new StringContent(kind.ToString()), "kind");

        var streamContent = new StreamContent(content);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
        multipart.Add(streamContent, "file", fileName);

        return await client.PostMultipartAsync<BusinessMediaUploadResponse>("businesses/media", multipart, ct);
    }

    public Task<MapLinkPreviewResponse> MapPreviewAsync(string mapLocationUrl, CancellationToken ct = default) =>
        client.GetAsync<MapLinkPreviewResponse>("businesses/map-preview" + GatewayClient.Query(("url", mapLocationUrl)), ct);

    public Task DeleteAsync(string id, CancellationToken ct = default) =>
        client.SendAsync(HttpMethod.Delete, $"businesses/{id}", null, ct);

    public Task<PagedResult<RatingDto>> RatingsAsync(string id, int page, int pageSize, CancellationToken ct = default) =>
        client.GetAsync<PagedResult<RatingDto>>($"businesses/{id}/ratings?page={page}&pageSize={pageSize}", ct);
}

public sealed class RatingReportsApi(GatewayClient client) : IRatingReportsApi
{
    public Task<PagedResult<AdminRatingReportDto>> ListAsync(string? search, RatingReportStatus? status, int page, int pageSize, CancellationToken ct = default) =>
        client.GetAsync<PagedResult<AdminRatingReportDto>>("rating-reports" + GatewayClient.Query(
            ("search", search), ("status", status), ("page", page), ("pageSize", pageSize)), ct);

    public Task<AdminRatingReportDto> UpdateAsync(string id, AdminUpdateRatingReportRequest request, CancellationToken ct = default) =>
        client.PutAsync<AdminRatingReportDto>($"rating-reports/{id}", request, ct);
}

public sealed class CatalogApi(GatewayClient client) : ICatalogApi
{
    public Task<IReadOnlyList<CategoryDto>> CategoriesAsync(CancellationToken ct = default) =>
        client.GetAsync<IReadOnlyList<CategoryDto>>("catalog/categories", ct);

    public Task<IReadOnlyList<CountryDto>> CountriesAsync(CancellationToken ct = default) =>
        client.GetAsync<IReadOnlyList<CountryDto>>("catalog/countries", ct);

    public Task<IReadOnlyList<AdminCategoryDto>> ManageCategoriesAsync(CancellationToken ct = default) =>
        client.GetAsync<IReadOnlyList<AdminCategoryDto>>("catalog/manage/categories", ct);

    public Task<AdminCategoryDto> CreateCategoryAsync(AdminCategoryUpsertRequest request, CancellationToken ct = default) =>
        client.PostAsync<AdminCategoryDto>("catalog/manage/categories", request, ct);

    public Task<AdminCategoryDto> UpdateCategoryAsync(string id, AdminCategoryUpsertRequest request, CancellationToken ct = default) =>
        client.PutAsync<AdminCategoryDto>($"catalog/manage/categories/{id}", request, ct);

    public Task DeleteCategoryAsync(string id, CancellationToken ct = default) =>
        client.SendAsync(HttpMethod.Delete, $"catalog/manage/categories/{id}", null, ct);

    public Task<IReadOnlyList<AdminCountryDto>> ManageCountriesAsync(CancellationToken ct = default) =>
        client.GetAsync<IReadOnlyList<AdminCountryDto>>("catalog/manage/countries", ct);

    public Task<AdminCountryDto> CreateCountryAsync(AdminCountryUpsertRequest request, CancellationToken ct = default) =>
        client.PostAsync<AdminCountryDto>("catalog/manage/countries", request, ct);

    public Task<AdminCountryDto> UpdateCountryAsync(string id, AdminCountryUpsertRequest request, CancellationToken ct = default) =>
        client.PutAsync<AdminCountryDto>($"catalog/manage/countries/{id}", request, ct);

    public Task DeleteCountryAsync(string id, CancellationToken ct = default) =>
        client.SendAsync(HttpMethod.Delete, $"catalog/manage/countries/{id}", null, ct);
}

public sealed class ActivityApi(GatewayClient client) : IActivityApi
{
    public Task<PagedResult<ActivityLogDto>> ListAsync(string? search, string? platform, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct = default) =>
        client.GetAsync<PagedResult<ActivityLogDto>>("activity" + GatewayClient.Query(
            ("search", search), ("platform", platform), ("from", from), ("to", to), ("page", page), ("pageSize", pageSize)), ct);
}

public sealed class SupportMessagesApi(GatewayClient client) : ISupportMessagesApi
{
    public Task<PagedResult<SupportMessageSummaryDto>> ListAsync(string? search, SupportMessageStatus? status, int page, int pageSize, CancellationToken ct = default) =>
        client.GetAsync<PagedResult<SupportMessageSummaryDto>>("support-messages" + GatewayClient.Query(
            ("search", search), ("status", status), ("page", page), ("pageSize", pageSize)), ct);

    public Task<SupportMessageDetailDto> OpenAsync(string id, CancellationToken ct = default) =>
        client.PostAsync<SupportMessageDetailDto>($"support-messages/{id}/open", null, ct);

    public Task<SupportMessageDetailDto> ReplyAsync(string id, string message, CancellationToken ct = default) =>
        client.PostAsync<SupportMessageDetailDto>($"support-messages/{id}/replies", new AdminReplySupportRequest { Message = message }, ct);
}

public sealed class BusinessReportsApi(GatewayClient client) : IBusinessReportsApi
{
    public Task<PagedResult<AdminBusinessReportDto>> ListAsync(string? search, BusinessReportStatus? status, BusinessReportType? reportType, int page, int pageSize, CancellationToken ct = default) =>
        client.GetAsync<PagedResult<AdminBusinessReportDto>>("business-reports" + GatewayClient.Query(
            ("search", search), ("status", status), ("reportType", reportType), ("page", page), ("pageSize", pageSize)), ct);

    public Task DeleteAsync(string id, CancellationToken ct = default) =>
        client.SendAsync(HttpMethod.Delete, $"business-reports/{id}", null, ct);

    public Task SetStatusAsync(string id, BusinessReportStatus status, CancellationToken ct = default) =>
        client.SendAsync(HttpMethod.Put, $"business-reports/{id}/status?status={status}", null, ct);

    public Task SetBusinessStatusAsync(string id, bool isActive, CancellationToken ct = default) =>
        client.SendAsync(HttpMethod.Put, $"business-reports/{id}/business-status?isActive={isActive.ToString().ToLowerInvariant()}", null, ct);
}

public sealed class BannersApi(GatewayClient client) : IBannersApi
{
    public Task<IReadOnlyList<AdminBannerDto>> ListAsync(CancellationToken ct = default) =>
        client.GetAsync<IReadOnlyList<AdminBannerDto>>("banners", ct);

    public Task<AdminBannerDto> CreateAsync(AdminBannerUpsertRequest request, CancellationToken ct = default) =>
        client.PostAsync<AdminBannerDto>("banners", request, ct);

    public Task<AdminBannerDto> UpdateAsync(string id, AdminBannerUpsertRequest request, CancellationToken ct = default) =>
        client.PutAsync<AdminBannerDto>($"banners/{id}", request, ct);

    public Task DeleteAsync(string id, CancellationToken ct = default) =>
        client.SendAsync(HttpMethod.Delete, $"banners/{id}", null, ct);
}
