using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using OpenDirectory.Application.Contracts.Admin;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Services;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Domain.Exceptions;

namespace OpenDirectory.Application.Tests;

public class AccountsAndClaimsTests : IDisposable
{
    private readonly TestHost _host = new();

    public void Dispose() => _host.Dispose();

    private async Task<T> Run<T>(User? as_, Func<IServiceProvider, Task<T>> action)
    {
        _host.CurrentUser.Set(as_);
        using var scope = _host.Scope();
        return await action(scope.ServiceProvider);
    }

    private Task<AuthResponse> Register(string username, string? email = null) =>
        Run(null, sp => sp.GetRequiredService<IAuthService>().RegisterAsync(
            new RegisterRequest { Username = username, Password = "Passw0rd!", DisplayName = "Tester", Email = email }, default));

    private async Task<User> LoadUser(string id)
    {
        using var scope = _host.Scope();
        var db = scope.ServiceProvider.GetRequiredService<OpenDirectory.Infrastructure.Persistence.AppDbContext>();
        return db.Users.Single(u => u.Id == id);
    }

    private async Task<BusinessDetailDto> ApprovedBusiness(User admin) =>
        await Run(admin, sp => sp.GetRequiredService<IBusinessService>().CreateAsync(
            new CreateBusinessRequest { Name = "Claimable", CategoryId = _host.CategoryId, CountryCode = "MM" }, default));

    // ---- registration / sign-in -------------------------------------------------------------------

    [Fact]
    public async Task Register_needs_only_username_password_and_display_name()
    {
        var result = await Register("min_user");

        Assert.Equal("min_user", result.User.Username);
        Assert.Equal(string.Empty, result.User.Email);
        Assert.Equal("Unverified", result.User.VerificationStatus);
    }

    [Fact]
    public async Task Username_is_unique_ignoring_case_and_can_be_used_to_sign_in()
    {
        await Register("Sign_In");

        var ex = await Assert.ThrowsAsync<ConflictException>(() => Register("sign_in"));
        Assert.Equal(ErrorCodes.UsernameTaken, ex.Code);

        var login = await Run(null, sp => sp.GetRequiredService<IAuthService>()
            .LoginAsync(new LoginRequest { Username = "SIGN_IN", Password = "Passw0rd!" }, default));
        Assert.Equal("sign_in", login.User.Username);
    }

    [Fact]
    public async Task Optional_email_must_still_be_unique_when_given()
    {
        await Register("first_one", "same@x.com");

        var ex = await Assert.ThrowsAsync<ConflictException>(() => Register("second_one", "SAME@x.com"));
        Assert.Equal(ErrorCodes.EmailTaken, ex.Code);

        // Several users without an email do not clash with each other.
        await Register("no_email_1");
        await Register("no_email_2");
    }

    [Fact]
    public async Task Invalid_username_is_rejected()
    {
        await Assert.ThrowsAsync<ValidationException>(() => Register("a b"));
        await Assert.ThrowsAsync<ValidationException>(() => Register("ab"));
    }

    // ---- verification -----------------------------------------------------------------------------

    [Fact]
    public async Task Verification_needs_ids_and_a_contact_then_waits_for_admin_review()
    {
        var auth = await Register("verify_me");
        var user = await LoadUser(auth.User.Id);
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);

        var request = new SubmitVerificationRequest { IdFrontImageUrl = "users/identity/front.jpg", IdBackImageUrl = "users/identity/back.jpg" };

        // No phone and no email yet.
        await Assert.ThrowsAsync<ValidationException>(() =>
            Run(user, sp => sp.GetRequiredService<IUserService>().SubmitVerificationAsync(request, default)));

        var submitted = await Run(user, sp => sp.GetRequiredService<IUserService>()
            .SubmitVerificationAsync(request with { Phone = "+95 9 123" }, default));
        Assert.Equal("Pending", submitted.VerificationStatus);
        Assert.Equal("+95 9 123", submitted.Phone);

        var again = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Run(user, sp => sp.GetRequiredService<IUserService>().SubmitVerificationAsync(request, default)));
        Assert.Equal(ErrorCodes.VerificationNotAllowed, again.Code);

        var pending = await Run(admin, sp => sp.GetRequiredService<IAdminService>().GetUserAsync(user.Id, default));
        Assert.Contains("users/identity/front.jpg", pending.IdFrontImageUrl);

        var reviewed = await Run(admin, sp => sp.GetRequiredService<IAdminService>().ReviewVerificationAsync(user.Id,
            new AdminReviewVerificationRequest { Status = VerificationStatus.Verified, RowVersion = pending.RowVersion }, default));
        Assert.Equal("Verified", reviewed.VerificationStatus);
    }

    [Fact]
    public async Task Only_admins_review_verification()
    {
        var auth = await Register("not_admin");
        var user = await LoadUser(auth.User.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Run(user, sp => sp.GetRequiredService<IAdminService>()
            .ReviewVerificationAsync(user.Id, new AdminReviewVerificationRequest { Status = VerificationStatus.Verified, RowVersion = 1 }, default)));
    }

    // ---- location / notifications ---------------------------------------------------------------

    [Fact]
    public async Task Register_and_profile_update_keep_the_optional_location()
    {
        var auth = await Run(null, sp => sp.GetRequiredService<IAuthService>().RegisterAsync(new RegisterRequest
        {
            Username = "located", Password = "Passw0rd!", DisplayName = "Located",
            State = " Yangon ", City = "Insein", CountryCode = "mm"
        }, default));
        Assert.Equal("Yangon", auth.User.State);
        Assert.Equal("Insein", auth.User.City);
        Assert.Equal("MM", auth.User.CountryCode);

        var user = await LoadUser(auth.User.Id);
        var updated = await Run(user, sp => sp.GetRequiredService<IUserService>().UpdateCurrentAsync(new UpdateProfileRequest
        {
            DisplayName = "Located", PreferredLanguage = "en", RowVersion = auth.User.RowVersion, State = null, City = "Mandalay", CountryCode = "TH"
        }, default));
        Assert.Null(updated.State);
        Assert.Equal("Mandalay", updated.City);
        Assert.Equal("TH", updated.CountryCode);
    }

    [Fact]
    public async Task Rejecting_verification_notifies_the_user_with_the_reason()
    {
        var auth = await Register("to_reject");
        var user = await LoadUser(auth.User.Id);
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        await Run(user, sp => sp.GetRequiredService<IUserService>().SubmitVerificationAsync(new SubmitVerificationRequest
        {
            IdFrontImageUrl = "users/identity/front.jpg", IdBackImageUrl = "users/identity/back.jpg", Phone = "+95 9 123"
        }, default));

        var pending = await Run(admin, sp => sp.GetRequiredService<IAdminService>().GetUsersAsync(
            new AdminUserQuery { Verification = VerificationStatus.Pending }, default));
        var row = Assert.Single(pending.Items);
        Assert.Equal(user.Id, row.Id);

        await Run(admin, sp => sp.GetRequiredService<IAdminService>().ReviewVerificationAsync(user.Id,
            new AdminReviewVerificationRequest { Status = VerificationStatus.Rejected, Note = "ID photo is blurry", RowVersion = row.RowVersion }, default));

        Assert.Empty((await Run(admin, sp => sp.GetRequiredService<IAdminService>().GetUsersAsync(
            new AdminUserQuery { Verification = VerificationStatus.Pending }, default))).Items);

        // The submission confirmation plus the decision.
        var unread = await Run(user, sp => sp.GetRequiredService<INotificationService>().GetUnreadCountAsync(default));
        Assert.Equal(2, unread.Count);

        var list = await Run(user, sp => sp.GetRequiredService<INotificationService>().GetMineAsync(1, 20, default));
        Assert.Single(list.Items, n => n.Type == "VerificationSubmitted");
        var message = Assert.Single(list.Items, n => n.Type == "VerificationRejected");
        Assert.Equal("ID photo is blurry", message.Reason);
        Assert.False(message.IsRead);

        var read = await Run(user, sp => sp.GetRequiredService<INotificationService>().MarkReadAsync(message.Id, default));
        Assert.True(read.IsRead);
        Assert.Equal(1, (await Run(user, sp => sp.GetRequiredService<INotificationService>().GetUnreadCountAsync(default))).Count);

        // Messages are private to their owner.
        var other = await _host.AddUserAsync("other@x.com");
        await Assert.ThrowsAsync<NotFoundException>(() =>
            Run(other, sp => sp.GetRequiredService<INotificationService>().GetAsync(message.Id, default)));
    }

    [Fact]
    public async Task Approving_verification_notifies_the_user()
    {
        var auth = await Register("to_approve");
        var user = await LoadUser(auth.User.Id);
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);

        await Run(admin, sp => sp.GetRequiredService<IAdminService>().ReviewVerificationAsync(user.Id,
            new AdminReviewVerificationRequest { Status = VerificationStatus.Verified, RowVersion = user.RowVersion }, default));

        var list = await Run(user, sp => sp.GetRequiredService<INotificationService>().GetMineAsync(1, 20, default));
        Assert.Equal("VerificationApproved", Assert.Single(list.Items).Type);

        await Run(user, async sp =>
        {
            await sp.GetRequiredService<INotificationService>().MarkAllReadAsync(default);
            return 0;
        });
        Assert.Equal(0, (await Run(user, sp => sp.GetRequiredService<INotificationService>().GetUnreadCountAsync(default))).Count);
    }

    // ---- event notifications --------------------------------------------------------------------

    private async Task<List<NotificationDto>> Inbox(User user) =>
        (await Run(user, sp => sp.GetRequiredService<INotificationService>().GetMineAsync(1, 50, default))).Items.ToList();

    [Fact]
    public async Task Submitting_verification_confirms_to_the_user_with_a_message()
    {
        var auth = await Register("submitter");
        var user = await LoadUser(auth.User.Id);
        await Run(user, sp => sp.GetRequiredService<IUserService>().SubmitVerificationAsync(new SubmitVerificationRequest
        {
            IdFrontImageUrl = "users/identity/front.jpg", IdBackImageUrl = "users/identity/back.jpg", Phone = "+95 9 123"
        }, default));

        var message = Assert.Single(await Inbox(user));
        Assert.Equal("VerificationSubmitted", message.Type);
        Assert.False(message.IsRead);
    }

    [Fact]
    public async Task Message_text_is_localized_by_the_server_when_it_is_read()
    {
        var owner = await _host.AddUserAsync("owner@x.com", UserRole.Admin);
        var business = await ApprovedBusiness(owner);
        var fan = await _host.AddUserAsync("fan@x.com");
        await Run(fan, sp => sp.GetRequiredService<IEngagementService>().RateAsync(business.Id, new RateBusinessRequest { Rating = 5 }, default));

        _host.CurrentUser.Language = "en";
        var english = Assert.Single(await Inbox(owner));
        Assert.Equal("New rating on Claimable", english.Title);
        Assert.Contains("5/5", english.Message);
        Assert.Contains(fan.DisplayName, english.Message);

        _host.CurrentUser.Language = "my-MM";
        var burmese = Assert.Single(await Inbox(owner));
        Assert.Equal(english.Id, burmese.Id);
        Assert.DoesNotContain("New rating", burmese.Title);
        Assert.Contains("Claimable", burmese.Title);
        Assert.Contains(fan.DisplayName, burmese.Message);
    }

    [Fact]
    public async Task Owner_is_notified_when_the_business_is_rated_liked_and_saved_but_not_for_own_actions()
    {
        var owner = await _host.AddUserAsync("owner@x.com", UserRole.Admin);
        var business = await ApprovedBusiness(owner);
        var fan = await _host.AddUserAsync("fan@x.com");

        await Run(fan, sp => sp.GetRequiredService<IEngagementService>().RateAsync(business.Id, new RateBusinessRequest { Rating = 4, Comment = "Great food" }, default));
        await Run(fan, sp => sp.GetRequiredService<IEngagementService>().LikeAsync(business.Id, default));
        await Run(fan, sp => sp.GetRequiredService<IEngagementService>().FavoriteAsync(business.Id, default));
        // Liking your own business sends nothing.
        await Run(owner, sp => sp.GetRequiredService<IEngagementService>().LikeAsync(business.Id, default));

        var inbox = await Inbox(owner);
        Assert.Equal(3, inbox.Count);
        var rated = Assert.Single(inbox, n => n.Type == "BusinessRated");
        Assert.Equal("Great food", rated.Reason);
        Assert.Contains("4/5", rated.Message);
        Assert.Single(inbox, n => n.Type == "BusinessLiked");
        Assert.Single(inbox, n => n.Type == "BusinessFavorited");
        Assert.Empty(await Inbox(fan));
    }

    [Fact]
    public async Task Claim_events_notify_claimant_and_owner_and_the_losing_claimants()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        var business = await ApprovedBusiness(admin);
        var winner = await _host.AddUserAsync("winner@x.com");
        var loser = await _host.AddUserAsync("loser@x.com");

        var winning = await Run(winner, sp => sp.GetRequiredService<IClaimService>().CreateAsync(business.Id, default));
        await Run(loser, sp => sp.GetRequiredService<IClaimService>().CreateAsync(business.Id, default));
        // Asking again does not send a second message.
        await Run(winner, sp => sp.GetRequiredService<IClaimService>().CreateAsync(business.Id, default));

        Assert.Single(await Inbox(winner), n => n.Type == "ClaimSubmitted");
        Assert.Equal(2, (await Inbox(admin)).Count(n => n.Type == "ClaimReceived"));

        await Run(admin, sp => sp.GetRequiredService<IAdminService>().ReviewClaimAsync(winning.Id,
            new AdminReviewClaimRequest { Status = ClaimStatus.Approved, ReviewNote = "Looks good", RowVersion = winning.RowVersion }, default));

        var approved = Assert.Single(await Inbox(winner), n => n.Type == "ClaimApproved");
        Assert.Equal("Looks good", approved.Reason);
        Assert.Single(await Inbox(loser), n => n.Type == "ClaimRejected");
    }

    [Fact]
    public async Task Owner_is_notified_when_an_admin_changes_the_business_status()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        var business = await ApprovedBusiness(admin);
        var owner = await _host.AddUserAsync("owner@x.com");
        var winning = await Run(owner, sp => sp.GetRequiredService<IClaimService>().CreateAsync(business.Id, default));
        await Run(admin, sp => sp.GetRequiredService<IAdminService>().ReviewClaimAsync(winning.Id,
            new AdminReviewClaimRequest { Status = ClaimStatus.Approved, RowVersion = winning.RowVersion }, default));
        var current = await Run(admin, sp => sp.GetRequiredService<IBusinessService>().GetAsync(business.Id, default));

        await Run(admin, sp => sp.GetRequiredService<IAdminService>().UpdateBusinessStatusAsync(business.Id,
            new UpdateBusinessStatusRequest { Status = BusinessStatus.Disabled, RowVersion = current.RowVersion }, default));

        Assert.Single(await Inbox(owner), n => n.Type == "BusinessDisabled");
    }

    // ---- claims -----------------------------------------------------------------------------------

    [Fact]
    public async Task Claim_is_idempotent_and_owners_cannot_claim_their_own_business()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        var business = await ApprovedBusiness(admin);
        var claimant = await _host.AddUserAsync("claimant@x.com");

        var first = await Run(claimant, sp => sp.GetRequiredService<IClaimService>().CreateAsync(business.Id, default));
        var second = await Run(claimant, sp => sp.GetRequiredService<IClaimService>().CreateAsync(business.Id, default));
        Assert.Equal(first.Id, second.Id);
        Assert.Equal("Pending", first.Status);
        Assert.False(first.AlreadyExisted);
        Assert.True(second.AlreadyExisted);

        var own = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Run(admin, sp => sp.GetRequiredService<IClaimService>().CreateAsync(business.Id, default)));
        Assert.Equal(ErrorCodes.AlreadyOwner, own.Code);
    }

    [Fact]
    public async Task Claimant_adds_documents_and_notes_and_only_sees_their_own_claims()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        var business = await ApprovedBusiness(admin);
        var claimant = await _host.AddUserAsync("claimant@x.com");
        var stranger = await _host.AddUserAsync("stranger@x.com");

        var claim = await Run(claimant, sp => sp.GetRequiredService<IClaimService>().CreateAsync(business.Id, default));
        var updated = await Run(claimant, sp => sp.GetRequiredService<IClaimService>().UpdateAsync(claim.Id,
            new UpdateClaimRequest
            {
                Notes = "  I run this shop  ", LegalName = " Ma Hla ", ContactPhone = "+95 9 555", ContactEmail = "owner@shop.com",
                DocumentUrls = ["businesses/claims/a.pdf", "businesses/claims/b.jpg"], RowVersion = claim.RowVersion
            }, default));

        Assert.Equal("I run this shop", updated.Notes);
        Assert.Equal("Ma Hla", updated.LegalName);
        Assert.Equal("+95 9 555", updated.ContactPhone);
        Assert.Equal("owner@shop.com", updated.ContactEmail);
        Assert.Equal(2, updated.DocumentUrls.Count);

        var mine = await Run(claimant, sp => sp.GetRequiredService<IClaimService>().GetMineAsync(new ClaimListRequest(), default));
        Assert.Single(mine.Items);
        Assert.Empty((await Run(stranger, sp => sp.GetRequiredService<IClaimService>().GetMineAsync(new ClaimListRequest(), default))).Items);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Run(stranger, sp => sp.GetRequiredService<IClaimService>().GetAsync(claim.Id, default)));
        await Assert.ThrowsAsync<NotFoundException>(() => Run(stranger, sp => sp.GetRequiredService<IClaimService>()
            .UpdateAsync(claim.Id, new UpdateClaimRequest { Notes = "mine now", RowVersion = updated.RowVersion }, default)));
    }

    [Fact]
    public async Task Approving_a_claim_transfers_ownership_and_closes_competing_claims()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        var business = await ApprovedBusiness(admin);
        var winner = await _host.AddUserAsync("winner@x.com");
        var loser = await _host.AddUserAsync("loser@x.com");

        var winning = await Run(winner, sp => sp.GetRequiredService<IClaimService>().CreateAsync(business.Id, default));
        var losing = await Run(loser, sp => sp.GetRequiredService<IClaimService>().CreateAsync(business.Id, default));

        var reviewed = await Run(admin, sp => sp.GetRequiredService<IAdminService>().ReviewClaimAsync(winning.Id,
            new AdminReviewClaimRequest { Status = ClaimStatus.Approved, ReviewNote = "Documents check out", RowVersion = winning.RowVersion }, default));
        Assert.Equal("Approved", reviewed.Status);

        var detail = await Run(admin, sp => sp.GetRequiredService<IBusinessService>().GetAsync(business.Id, default));
        Assert.Equal(winner.Id, detail.OwnerUserId);

        var other = await Run(loser, sp => sp.GetRequiredService<IClaimService>().GetAsync(losing.Id, default));
        Assert.Equal("Rejected", other.Status);

        // A reviewed claim can no longer be edited by the claimant or reviewed again.
        var locked = await Assert.ThrowsAsync<BusinessRuleException>(() => Run(winner, sp => sp.GetRequiredService<IClaimService>()
            .UpdateAsync(winning.Id, new UpdateClaimRequest { Notes = "late", RowVersion = reviewed.RowVersion }, default)));
        Assert.Equal(ErrorCodes.ClaimNotEditable, locked.Code);
        await Assert.ThrowsAsync<BusinessRuleException>(() => Run(admin, sp => sp.GetRequiredService<IAdminService>().ReviewClaimAsync(winning.Id,
            new AdminReviewClaimRequest { Status = ClaimStatus.Rejected, RowVersion = reviewed.RowVersion }, default)));
    }

    [Fact]
    public async Task Admin_lists_claims_by_status_and_non_admins_cannot()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        var business = await ApprovedBusiness(admin);
        var claimant = await _host.AddUserAsync("claimant@x.com");
        await Run(claimant, sp => sp.GetRequiredService<IClaimService>().CreateAsync(business.Id, default));

        var pending = await Run(admin, sp => sp.GetRequiredService<IAdminService>().GetClaimsAsync(new ClaimListRequest { Status = ClaimStatus.Pending }, default));
        Assert.Single(pending.Items);
        Assert.Equal("Claimable", pending.Items[0].BusinessName);
        Assert.Empty((await Run(admin, sp => sp.GetRequiredService<IAdminService>().GetClaimsAsync(new ClaimListRequest { Status = ClaimStatus.Approved }, default))).Items);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Run(claimant, sp => sp.GetRequiredService<IAdminService>().GetClaimsAsync(new ClaimListRequest(), default)));
    }
}
