using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;

namespace OpenDirectory.Application.Common;

/// <summary>
/// Server-side localized texts of the in-app messages. A message is stored as its type plus the values it
/// mentions (who, which business, rating) and turned into text only when it is read, in the language of the
/// reader's request - so it follows the language the user has selected in the app.
/// </summary>
internal static class NotificationTexts
{
    public const string English = "en";
    public const string Burmese = "my";

    // A null message body means the text was written by a person (support reply) and is kept as stored.
    private sealed record Template(string TitleEn, string? MessageEn, string TitleMy, string? MessageMy);

    // Placeholders: {actor} = the other user, {subject} = business name, {rating} = stars given.
    private static readonly Dictionary<NotificationType, Template> Templates = new()
    {
        [NotificationType.VerificationSubmitted] = new(
            "Verification request submitted",
            "We received your verification request and are reviewing it. We will notify you of the result.",
            "အတည်ပြုရန် တောင်းဆိုမှု တင်သွင်းပြီးပါပြီ",
            "သင့်အကောင့် အတည်ပြုရန် တောင်းဆိုမှုကို လက်ခံရရှိပြီး စစ်ဆေးနေပါသည်။ ရလဒ်ကို အသိပေးပါမည်။"),
        [NotificationType.VerificationApproved] = new(
            "Account verified",
            "Your verification request was approved. Your account is now verified.",
            "အကောင့် အတည်ပြုပြီးပါပြီ",
            "သင့်အကောင့်ကို အတည်ပြုပြီးဖြစ်ပါသည်။"),
        [NotificationType.VerificationRejected] = new(
            "Verification request rejected",
            "Your verification request was rejected. You can review your details and submit a new request.",
            "အတည်ပြုရန် တောင်းဆိုမှု ပယ်ချခံရပါသည်",
            "သင့်အကောင့် အတည်ပြုရန် တောင်းဆိုမှုကို ပယ်ချလိုက်ပါသည်။ အချက်အလက်များကို စစ်ဆေးပြီး ပြန်လည်တင်သွင်းနိုင်ပါသည်။"),
        [NotificationType.BusinessRated] = new(
            "New rating on {subject}",
            "{actor} rated {subject} {rating}/5.",
            "{subject} အတွက် အမှတ်ပေးမှုအသစ်",
            "{actor} က {subject} ကို ကြယ် {rating} ပွင့် ပေးခဲ့သည်။"),
        [NotificationType.BusinessLiked] = new(
            "Your business was liked",
            "{actor} liked {subject}.",
            "သင့်လုပ်ငန်းကို လိုက်ခ်လုပ်ခဲ့သည်",
            "{actor} က {subject} ကို လိုက်ခ်လုပ်ခဲ့သည်။"),
        [NotificationType.BusinessFavorited] = new(
            "Your business was saved",
            "{actor} added {subject} to their favorites.",
            "သင့်လုပ်ငန်းကို သိမ်းထားခဲ့သည်",
            "{actor} က {subject} ကို အကြိုက်ဆုံးထဲ ထည့်ခဲ့သည်။"),
        [NotificationType.ClaimSubmitted] = new(
            "Claim submitted",
            "Your claim for {subject} was submitted and is in review. We will notify you once it has been reviewed.",
            "တောင်းဆိုမှု တင်သွင်းပြီးပါပြီ",
            "{subject} အတွက် သင်၏ တောင်းဆိုမှုကို တင်သွင်းပြီး စစ်ဆေးနေပါသည်။ စစ်ဆေးပြီးပါက အသိပေးပါမည်။"),
        [NotificationType.ClaimReceived] = new(
            "New claim on your business",
            "{actor} submitted an ownership claim for {subject}. Our team is reviewing it.",
            "သင့်လုပ်ငန်းအပေါ် တောင်းဆိုမှုအသစ်",
            "{actor} က {subject} ကို ပိုင်ဆိုင်ကြောင်း တောင်းဆိုခဲ့သည်။ ကျွန်ုပ်တို့အဖွဲ့ စစ်ဆေးနေပါသည်။"),
        [NotificationType.ClaimApproved] = new(
            "Claim approved",
            "Your claim for {subject} was approved. You are now the owner of this business.",
            "တောင်းဆိုမှု အတည်ပြုပြီး",
            "{subject} အတွက် သင်၏ တောင်းဆိုမှုကို အတည်ပြုပြီးပါပြီ။ ယခု သင်သည် ဤလုပ်ငန်း၏ ပိုင်ရှင်ဖြစ်ပါသည်။"),
        [NotificationType.ClaimRejected] = new(
            "Claim rejected",
            "Your claim for {subject} was rejected.",
            "တောင်းဆိုမှု ပယ်ချခံရသည်",
            "{subject} အတွက် သင်၏ တောင်းဆိုမှုကို ပယ်ချလိုက်ပါသည်။"),
        [NotificationType.BusinessApproved] = new(
            "Business approved",
            "{subject} was approved and is now visible to everyone.",
            "လုပ်ငန်း အတည်ပြုပြီး",
            "{subject} ကို အတည်ပြုပြီး လူတိုင်း မြင်နိုင်ပါပြီ။"),
        [NotificationType.BusinessRejected] = new(
            "Business rejected",
            "{subject} was rejected and is not visible to others.",
            "လုပ်ငန်း ပယ်ချခံရသည်",
            "{subject} ကို ပယ်ချလိုက်ပါသည်။ အခြားသူများ မမြင်ရပါ။"),
        [NotificationType.BusinessDisabled] = new(
            "Business disabled",
            "{subject} was disabled and is no longer visible to others.",
            "လုပ်ငန်း ပိတ်ထားသည်",
            "{subject} ကို ပိတ်ထားပြီး အခြားသူများ မမြင်ရတော့ပါ။"),
        [NotificationType.SupportReceived] = new(
            "Support request received",
            "We received your message and will get back to you soon.",
            "အကူအညီ တောင်းဆိုမှု လက်ခံရရှိပြီး",
            "သင့်မက်ဆေ့ချ်ကို လက်ခံရရှိပါပြီ။ မကြာမီ ပြန်လည်ဖြေကြားပါမည်။"),
        [NotificationType.SupportReplied] = new(
            "Reply from support",
            null,
            "အကူအညီအဖွဲ့မှ ပြန်ကြားချက်",
            null)
    };

    // A rating that comes with a written review reads as a review.
    private static readonly Template ReviewTemplate = new(
        "New review on {subject}",
        "{actor} rated {subject} {rating}/5 and left a review.",
        "{subject} အတွက် သုံးသပ်ချက်အသစ်",
        "{actor} က {subject} ကို ကြယ် {rating} ပွင့် ပေးပြီး သုံးသပ်ချက် ရေးခဲ့သည်။");

    /// <summary>"my" for Myanmar (also "my-MM", "my,en;q=0.8"); everything else is English.</summary>
    public static string Normalize(string? language) =>
        language is not null && language.Trim().StartsWith(Burmese, StringComparison.OrdinalIgnoreCase) ? Burmese : English;

    public static (string Title, string Message) Render(Notification n, string? language)
    {
        var template = n.Type == NotificationType.BusinessRated && !string.IsNullOrWhiteSpace(n.Reason)
            ? ReviewTemplate
            : Templates.GetValueOrDefault(n.Type);
        if (template is null) return (n.Title, n.Message);

        var burmese = Normalize(language) == Burmese;
        var message = burmese ? template.MessageMy : template.MessageEn;
        return (Fill(burmese ? template.TitleMy : template.TitleEn, n), message is null ? n.Message : Fill(message, n));
    }

    private static string Fill(string text, Notification n) => text
        .Replace("{actor}", n.ActorName ?? string.Empty)
        .Replace("{subject}", n.SubjectName ?? string.Empty)
        .Replace("{rating}", n.Rating?.ToString() ?? string.Empty);
}

/// <summary>Creates the in-app messages for the important events (text is localized when the message is read).</summary>
internal static class NotificationFactory
{
    private static Notification Create(User recipient, NotificationType type, string? actor = null, string? subject = null, int? rating = null, string? reason = null)
    {
        var n = new Notification
        {
            UserId = recipient.Id,
            Type = type,
            ActorName = actor,
            SubjectName = subject,
            Rating = rating,
            Reason = reason.NullIfBlank()
        };
        // English copy kept with the message as a fallback for readers that cannot localize.
        (n.Title, n.Message) = NotificationTexts.Render(n, NotificationTexts.English);
        return n;
    }

    public static Notification VerificationSubmitted(User user) => Create(user, NotificationType.VerificationSubmitted);

    public static Notification Verification(User user, VerificationStatus status) =>
        Create(user, status == VerificationStatus.Verified ? NotificationType.VerificationApproved : NotificationType.VerificationRejected,
            reason: user.VerificationNote);

    public static Notification Rated(User owner, string actor, string business, int rating, string? comment) =>
        Create(owner, NotificationType.BusinessRated, actor, business, rating, comment);

    public static Notification Liked(User owner, string actor, string business) =>
        Create(owner, NotificationType.BusinessLiked, actor, business);

    public static Notification Favorited(User owner, string actor, string business) =>
        Create(owner, NotificationType.BusinessFavorited, actor, business);

    public static Notification ClaimSubmitted(User claimant, string business) =>
        Create(claimant, NotificationType.ClaimSubmitted, subject: business);

    public static Notification ClaimReceived(User owner, string claimant, string business) =>
        Create(owner, NotificationType.ClaimReceived, claimant, business);

    public static Notification ClaimDecision(User claimant, string business, bool approved, string? note) =>
        Create(claimant, approved ? NotificationType.ClaimApproved : NotificationType.ClaimRejected, subject: business, reason: note);

    /// <summary>Null for <see cref="BusinessStatus.Pending"/>, which is not worth a message.</summary>
    public static Notification? BusinessStatusChanged(User owner, string business, BusinessStatus status) => status switch
    {
        BusinessStatus.Approved => Create(owner, NotificationType.BusinessApproved, subject: business),
        BusinessStatus.Rejected => Create(owner, NotificationType.BusinessRejected, subject: business),
        BusinessStatus.Disabled => Create(owner, NotificationType.BusinessDisabled, subject: business),
        _ => null
    };

    public static Notification SupportReceived(User user) => Create(user, NotificationType.SupportReceived);

    /// <summary>The reply text is the message body itself; the title is localized when it is read.</summary>
    public static Notification SupportReplied(User user, string reply)
    {
        var n = Create(user, NotificationType.SupportReplied);
        n.Message = reply;
        return n;
    }
}
