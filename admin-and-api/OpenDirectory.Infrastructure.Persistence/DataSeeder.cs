using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;

namespace OpenDirectory.Infrastructure.Persistence;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; }
    public string? AdminUsername { get; set; }
    public string? AdminEmail { get; set; }
    public string? AdminPassword { get; set; }
    public bool DemoData { get; set; }
}

public static class DataSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<SeedOptions>>().Value;
        if (!options.Enabled) return;

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DataSeeder));

        await ResetAllDataAsync(db, logger, ct);

        await EnsureCatalogDataAsync(db, logger, ct);

        User? admin = null;
        if (!string.IsNullOrWhiteSpace(options.AdminEmail) && !string.IsNullOrWhiteSpace(options.AdminPassword))
        {
            var email = options.AdminEmail.Trim().ToLowerInvariant();
            admin = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
            if (admin is null)
            {
                admin = new User
                {
                    Username = string.IsNullOrWhiteSpace(options.AdminUsername) ? "admin" : options.AdminUsername.Trim().ToLowerInvariant(),
                    Email = email,
                    DisplayName = "Administrator",
                    PasswordHash = hasher.Hash(options.AdminPassword),
                    Role = UserRole.Admin
                };
                db.Users.Add(admin);
                await db.SaveChangesAsync(ct);
                logger.LogInformation("Seeded admin user {Email}", email);
            }
        }

        if (options.DemoData && admin is not null)
            await SeedDemoDataAsync(db, hasher, admin, logger, ct);
    }

    private static async Task ResetAllDataAsync(AppDbContext db, ILogger logger, CancellationToken ct)
    {
        await db.Database.EnsureDeletedAsync(ct);
        await db.Database.EnsureCreatedAsync(ct);
        logger.LogInformation("Recreated MongoDB database before fresh seed.");
    }

    private static async Task EnsureCatalogDataAsync(AppDbContext db, ILogger logger, CancellationToken ct)
    {
        var categorySeeds = new (string NameEn, string NameMy, string? Icon, int SortOrder)[]
        {
            ("Restaurants", "စားသောက်ဆိုင်", "restaurant", 10),
            ("Cafes & Bakeries", "ကော်ဖီဆိုင်နှင့် မုန့်ဖို", "cafe", 20),
            ("Health & Medical", "ကျန်းမာရေးနှင့် ဆေးဘက်", "medical", 30),
            ("Beauty & Spa", "အလှအပနှင့် စပါ", "spa", 40),
            ("Hotels & Travel", "ဟိုတယ်နှင့် ခရီးသွား", "hotel", 50),
            ("Education", "ပညာရေး", "school", 60),
            ("Fitness & Sports", "လေ့ကျင့်ခန်းနှင့် အားကစား", "fitness", 70),
            ("Automotive", "ယာဉ်နှင့် ပြုပြင်ထိန်းသိမ်း", "car", 80)
        };

        var countrySeeds = new (string Code, string NameEn, string NameMy)[]
        {
            ("MM", "Myanmar", "မြန်မာ"),
            ("TH", "Thailand", "ထိုင်း"),
            ("SG", "Singapore", "စင်္ကာပူ"),
            ("AU", "Australia", "ဩစတြေးလျ"),
            ("MY", "Malaysia", "မလေးရှား"),
            ("CA", "Canada", "ကနေဒါ"),
            ("VN", "Vietnam", "ဗီယက်နမ်"),
            ("KH", "Cambodia", "ကမ္ဘောဒီးယား"),
            ("ID", "Indonesia", "အင်ဒိုနီးရှား"),
            ("AE", "United Arab Emirates", "ယူအေအီး"),
            ("PH", "Philippines", "ဖိလစ်ပိုင်"),
            ("NZ", "New Zealand", "နယူးဇီလန်"),
            ("LK", "Sri Lanka", "သီရိလင်္ကာ"),
            ("KR", "South Korea", "တောင်ကိုရီးယား"),
            ("TW", "Taiwan", "ထိုင်ဝမ်")
        };

        var categoriesByName = await db.Categories
            .ToDictionaryAsync(c => c.NameEn, StringComparer.OrdinalIgnoreCase, ct);
        var countriesByCode = await db.Countries
            .ToDictionaryAsync(c => c.Code, StringComparer.OrdinalIgnoreCase, ct);

        var addedCategories = 0;
        foreach (var seed in categorySeeds)
        {
            if (categoriesByName.ContainsKey(seed.NameEn))
                continue;

            db.Categories.Add(new Category
            {
                NameEn = seed.NameEn,
                NameMy = seed.NameMy,
                Icon = seed.Icon,
                SortOrder = seed.SortOrder,
                IsActive = true
            });
            addedCategories++;
        }

        var addedCountries = 0;
        foreach (var seed in countrySeeds)
        {
            if (countriesByCode.ContainsKey(seed.Code))
                continue;

            db.Countries.Add(new Country
            {
                Code = seed.Code,
                NameEn = seed.NameEn,
                NameMy = seed.NameMy,
                IsActive = true
            });
            addedCountries++;
        }

        if (addedCategories > 0 || addedCountries > 0)
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Ensured catalog seed data (added categories: {CategoryCount}, added countries: {CountryCount})", addedCategories, addedCountries);
        }
    }

    private static async Task SeedDemoDataAsync(AppDbContext db, IPasswordHasher hasher, User admin, ILogger logger, CancellationToken ct)
    {
        var categories = await db.Categories.OrderBy(c => c.SortOrder).ToListAsync(ct);
        if (categories.Count == 0)
        {
            logger.LogWarning("Demo data seed skipped because no categories exist.");
            return;
        }

        var usersByEmail = await db.Users
            .Where(u => u.Email == "demo.one@example.com" || u.Email == "demo.two@example.com" || u.Email == "demo.three@example.com")
            .ToDictionaryAsync(u => u.Email, ct);

        User GetOrCreateUser(string email, string displayName)
        {
            if (usersByEmail.TryGetValue(email, out var existing))
                return existing;

            var user = new User
            {
                Username = email.Split('@')[0],
                Email = email,
                DisplayName = displayName,
                PasswordHash = hasher.Hash("Demo1234!")
            };
            db.Users.Add(user);
            usersByEmail[email] = user;
            return user;
        }

        var owners = new[]
        {
            GetOrCreateUser("demo.one@example.com", "Demo Owner One"),
            GetOrCreateUser("demo.two@example.com", "Demo Owner Two"),
            GetOrCreateUser("demo.three@example.com", "Demo Owner Three")
        };

        Category Cat(string name) => categories.FirstOrDefault(c => c.NameEn == name) ?? categories[0];

        var samples = new (string Name, string Cat, string City, string Country, string Desc)[]
        {
            ("Golden Valley Restaurant", "Restaurants", "Yangon", "MM", "Traditional Myanmar dishes in a relaxed setting."),
            ("Sunrise Cafe", "Cafes & Bakeries", "Mandalay", "MM", "Specialty coffee and fresh pastries every morning."),
            ("City Care Clinic", "Health & Medical", "Bangkok", "TH", "Family clinic with English and Thai speaking doctors."),
            ("Lotus Spa & Wellness", "Beauty & Spa", "Singapore", "SG", "Massage, facials and wellness treatments."),
            ("Harbor View Hotel", "Hotels & Travel", "Sydney", "AU", "Boutique hotel close to the harbour."),
            ("CodeNest Academy", "Education", "Chiang Mai", "TH", "Coding bootcamps and tech workshops."),
            ("Urban Fit Gym", "Fitness & Sports", "Kuala Lumpur", "MY", "24/7 gym with personal trainers."),
            ("Maple Auto Care", "Automotive", "Toronto", "CA", "Honest car servicing and repairs."),
            ("Riverfront Grill", "Restaurants", "Naypyidaw", "MM", "Family-friendly grill house with local flavors."),
            ("Moonlight Bistro", "Restaurants", "Da Nang", "VN", "Modern bistro with seasonal tasting menus."),
            ("Bread & Bean", "Cafes & Bakeries", "Phnom Penh", "KH", "Artisan breads and small-batch coffee."),
            ("Pulse Health Center", "Health & Medical", "Ho Chi Minh City", "VN", "Outpatient diagnostics and preventive care."),
            ("Orchid Beauty Lounge", "Beauty & Spa", "Jakarta", "ID", "Hair, skin, and nail care in one studio."),
            ("Skyline Suites", "Hotels & Travel", "Dubai", "AE", "Business-friendly suites near major transit lines."),
            ("NextStep Learning Hub", "Education", "Penang", "MY", "Language and STEM classes for teens and adults."),
            ("Peak Performance Club", "Fitness & Sports", "Manila", "PH", "Strength and conditioning with certified coaches."),
            ("Prime Auto Garage", "Automotive", "Auckland", "NZ", "European and Japanese car specialists."),
            ("Cedar Family Diner", "Restaurants", "Colombo", "LK", "All-day dining with regional comfort food."),
            ("Bean Harbor Roastery", "Cafes & Bakeries", "Seoul", "KR", "Single-origin coffee and hand-crafted desserts."),
            ("North Star Clinic", "Health & Medical", "Taipei", "TW", "Comprehensive primary care for families."),
            ("Velvet Touch Spa", "Beauty & Spa", "Bali", "ID", "Balinese massage and organic skincare treatments.")
        };

        var existingBusinessNames = await db.Businesses
            .Select(b => b.Name)
            .ToListAsync(ct);
        var existingNameSet = existingBusinessNames.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var addedBusinesses = 0;
        for (var i = 0; i < samples.Length; i++)
        {
            var s = samples[i];
            if (existingNameSet.Contains(s.Name))
                continue;

            var owner = owners[i % owners.Length];
            db.Businesses.Add(new Business
            {
                OwnerUserId = owner.Id,
                CategoryId = Cat(s.Cat).Id,
                Name = s.Name,
                Description = s.Desc,
                City = s.City,
                CountryCode = s.Country,
                Status = BusinessStatus.Approved,
                Phone = "+1 555 0100",
                Website = "https://example.com",
                FacebookUrl = "https://www.facebook.com/example",
                InstagramUrl = "https://www.instagram.com/example",
                TiktokUrl = "https://www.tiktok.com/@example",
                YoutubeUrl = "https://www.youtube.com/@example"
            });
            addedBusinesses++;
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Ensured demo data ({UserCount} users, up to {TargetBusinessCount} businesses, added {AddedBusinesses})", owners.Length, samples.Length, addedBusinesses);
    }
}
