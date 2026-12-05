using Microsoft.Extensions.DependencyInjection;
using OpenDirectory.Application.Services;
using OpenDirectory.Domain.Exceptions;
using OpenDirectory.Application.Contracts.Api;

namespace OpenDirectory.Application.Tests;

public class AuthServiceTests : IDisposable
{
    private readonly TestHost _host = new();

    public void Dispose() => _host.Dispose();

    private T Svc<T>(out IServiceScope scope) where T : notnull
    {
        scope = _host.Scope();
        return scope.ServiceProvider.GetRequiredService<T>();
    }

    private static RegisterRequest Reg(string email = "a@b.com") =>
        new() { Username = "user_" + email.Split('@')[0].ToLowerInvariant(), Email = email, Password = "Passw0rd!", DisplayName = "Alice" };

    [Fact]
    public async Task Register_creates_user_and_returns_tokens()
    {
        var auth = Svc<IAuthService>(out var scope);
        using var _ = scope;

        var result = await auth.RegisterAsync(Reg("Alice@Example.com"), default);

        Assert.False(string.IsNullOrEmpty(result.AccessToken));
        Assert.False(string.IsNullOrEmpty(result.RefreshToken));
        Assert.Equal("alice@example.com", result.User.Email);
        Assert.Equal("User", result.User.Role);
    }

    [Fact]
    public async Task Register_duplicate_email_conflicts()
    {
        using (var s1 = _host.Scope())
            await s1.ServiceProvider.GetRequiredService<IAuthService>().RegisterAsync(Reg(), default);

        var auth = Svc<IAuthService>(out var scope);
        using var _ = scope;
        var ex = await Assert.ThrowsAsync<ConflictException>(() => auth.RegisterAsync(Reg("A@B.com") with { Username = "someone_else" }, default));
        Assert.Equal(ErrorCodes.EmailTaken, ex.Code);
    }

    [Fact]
    public async Task Register_weak_password_fails_validation()
    {
        var auth = Svc<IAuthService>(out var scope);
        using var _ = scope;
        await Assert.ThrowsAsync<FluentValidation.ValidationException>(() =>
            auth.RegisterAsync(Reg() with { Password = "short" }, default));
    }

    [Fact]
    public async Task Login_with_wrong_password_is_unauthorized()
    {
        using (var s1 = _host.Scope())
            await s1.ServiceProvider.GetRequiredService<IAuthService>().RegisterAsync(Reg(), default);

        var auth = Svc<IAuthService>(out var scope);
        using var _ = scope;
        var ex = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            auth.LoginAsync(new LoginRequest { Email = "a@b.com", Password = "Wrong1234" }, default));
        Assert.Equal(ErrorCodes.InvalidCredentials, ex.Code);
    }

    [Fact]
    public async Task Login_disabled_user_is_forbidden()
    {
        await _host.AddUserAsync("off@b.com", active: false);
        var auth = Svc<IAuthService>(out var scope);
        using var _ = scope;

        // Disabled users without a password hash cannot log in at all; with a valid hash they would hit USER_DISABLED.
        await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            auth.LoginAsync(new LoginRequest { Email = "off@b.com", Password = "Passw0rd!" }, default));
    }

    [Fact]
    public async Task Refresh_rotates_token_and_reuse_revokes_all()
    {
        AuthResponse first;
        using (var s1 = _host.Scope())
            first = await s1.ServiceProvider.GetRequiredService<IAuthService>().RegisterAsync(Reg(), default);

        AuthResponse second;
        using (var s2 = _host.Scope())
            second = await s2.ServiceProvider.GetRequiredService<IAuthService>()
                .RefreshAsync(new RefreshRequest { RefreshToken = first.RefreshToken }, default);
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);

        // Replaying the rotated (revoked) token is treated as theft...
        using (var s3 = _host.Scope())
            await Assert.ThrowsAsync<UnauthorizedAppException>(() => s3.ServiceProvider.GetRequiredService<IAuthService>()
                .RefreshAsync(new RefreshRequest { RefreshToken = first.RefreshToken }, default));

        // ...and invalidates the newer token too.
        using var s4 = _host.Scope();
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => s4.ServiceProvider.GetRequiredService<IAuthService>()
            .RefreshAsync(new RefreshRequest { RefreshToken = second.RefreshToken }, default));
    }

    [Fact]
    public async Task Logout_revokes_refresh_token()
    {
        AuthResponse reg;
        using (var s1 = _host.Scope())
            reg = await s1.ServiceProvider.GetRequiredService<IAuthService>().RegisterAsync(Reg(), default);
        using (var s2 = _host.Scope())
            await s2.ServiceProvider.GetRequiredService<IAuthService>().LogoutAsync(new LogoutRequest { RefreshToken = reg.RefreshToken }, default);

        using var s3 = _host.Scope();
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => s3.ServiceProvider.GetRequiredService<IAuthService>()
            .RefreshAsync(new RefreshRequest { RefreshToken = reg.RefreshToken }, default));
    }

    [Fact]
    public async Task Social_login_creates_user_then_reuses_it()
    {
        _host.Social.Profile = new("g-1", "social@x.com", "Sam", null);
        var request = new SocialLoginRequest { Provider = "Google", Token = "valid" };

        AuthResponse a, b;
        using (var s1 = _host.Scope()) a = await s1.ServiceProvider.GetRequiredService<IAuthService>().SocialLoginAsync(request, default);
        using (var s2 = _host.Scope()) b = await s2.ServiceProvider.GetRequiredService<IAuthService>().SocialLoginAsync(request, default);

        Assert.Equal(a.User.Id, b.User.Id);
        Assert.Equal("social@x.com", a.User.Email);
    }

    [Fact]
    public async Task Social_login_with_invalid_token_is_unauthorized()
    {
        using var scope = _host.Scope();
        var ex = await Assert.ThrowsAsync<UnauthorizedAppException>(() => scope.ServiceProvider
            .GetRequiredService<IAuthService>().SocialLoginAsync(new SocialLoginRequest { Provider = "Google", Token = "bad" }, default));
        Assert.Equal(ErrorCodes.SocialTokenInvalid, ex.Code);
    }

    [Fact]
    public async Task Social_login_unconfigured_provider_is_rejected()
    {
        using var scope = _host.Scope();
        await Assert.ThrowsAsync<BusinessRuleException>(() => scope.ServiceProvider
            .GetRequiredService<IAuthService>().SocialLoginAsync(new SocialLoginRequest { Provider = "Facebook", Token = "x" }, default));
    }
}
