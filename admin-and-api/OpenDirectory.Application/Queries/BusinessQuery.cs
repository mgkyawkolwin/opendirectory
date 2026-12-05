using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Domain.Enums;

namespace OpenDirectory.Application.Queries;

/// <summary>Fully resolved query handed to the repository.</summary>
public sealed record BusinessQuery
{
    public string? Search { get; init; }
    public string? CategoryId { get; init; }
    public string? CountryCode { get; init; }
    public string? City { get; init; }
    public double? MinRating { get; init; }
    public BusinessSort Sort { get; init; } = BusinessSort.Newest;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public BusinessStatus? Status { get; init; }
    public string? OwnerUserId { get; init; }
    public string? FavoriteOfUserId { get; init; }
    public string? ViewerUserId { get; init; }
}

/// <summary>Fully resolved claim listing query handed to the repository.</summary>
public sealed record ClaimQuery
{
    public string? Search { get; init; }
    public ClaimStatus? Status { get; init; }
    public string? UserId { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
