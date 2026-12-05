using OpenDirectory.Domain.Common;

namespace OpenDirectory.Domain.Entities;

public class Category : BaseEntity
{
    public string NameEn { get; set; } = string.Empty;
    public string NameMy { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Country : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string NameMy { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
