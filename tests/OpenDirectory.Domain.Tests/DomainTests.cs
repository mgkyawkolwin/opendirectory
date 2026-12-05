using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Domain.Exceptions;

namespace OpenDirectory.Domain.Tests;

public class EntityTests
{
    [Fact]
    public void New_entities_get_a_unique_id_and_initial_row_version()
    {
        var a = new User();
        var b = new User();

        Assert.False(string.IsNullOrWhiteSpace(a.Id));
        Assert.NotEqual(a.Id, b.Id);
        Assert.Equal(1, a.RowVersion);
    }

    [Fact]
    public void New_user_defaults_to_an_active_english_speaking_regular_user()
    {
        var user = new User();

        Assert.Equal(UserRole.User, user.Role);
        Assert.Equal("en", user.PreferredLanguage);
        Assert.True(user.IsActive);
        Assert.Null(user.LastLoginAt);
    }

    [Fact]
    public void Enum_names_are_stable_because_they_are_serialised_as_strings()
    {
        Assert.Equal(["User", "Admin"], Enum.GetNames<UserRole>());
        Assert.Equal(["Pending", "Approved", "Rejected", "Disabled"], Enum.GetNames<BusinessStatus>());
    }
}

public class ExceptionTests
{
    [Fact]
    public void App_exceptions_expose_their_machine_readable_code()
    {
        var ex = new NotFoundException("business_not_found", "missing");

        Assert.Equal("business_not_found", ex.Code);
        Assert.Equal("missing", ex.Message);
        Assert.IsAssignableFrom<AppException>(ex);
    }

    [Fact]
    public void Concurrency_conflict_uses_the_well_known_error_code()
    {
        var ex = new ConcurrencyConflictException();

        Assert.Equal(ErrorCodes.ConcurrencyConflict, ex.Code);
    }
}
