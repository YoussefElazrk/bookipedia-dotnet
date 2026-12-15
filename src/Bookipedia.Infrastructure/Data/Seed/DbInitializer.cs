using Bookipedia.Domain.Entities;
using Bookipedia.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Bookipedia.Infrastructure.Data.Seed;

/// <summary>
/// Creates the database, the catalogue and the Identity roles on startup.
/// Everything here is idempotent: running it twice changes nothing.
/// </summary>
public static class DbInitializer
{
    public static async Task InitialiseAsync(IServiceProvider services, ILogger logger, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var db = provider.GetRequiredService<BookipediaDbContext>();
        await db.Database.MigrateAsync(cancellationToken);

        await SeedCatalogueAsync(db, logger, cancellationToken);
        await SeedIdentityAsync(provider, logger, cancellationToken);
    }

    private static async Task SeedCatalogueAsync(BookipediaDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        if (await db.Books.AnyAsync(cancellationToken))
        {
            return;
        }

        var categories = new[]
        {
            new Category { Name = "Psychology", Slug = "psychology" },
            new Category { Name = "Finance", Slug = "finance" },
            new Category { Name = "Self-Help", Slug = "self-help" },
            new Category { Name = "Fiction", Slug = "fiction" },
            new Category { Name = "Productivity", Slug = "productivity" },
            new Category { Name = "Classics", Slug = "classics" },
            new Category { Name = "Science", Slug = "science" },
            new Category { Name = "Leadership", Slug = "leadership" },
            new Category { Name = "Research", Slug = "research" },
            new Category { Name = "Spirituality", Slug = "spirituality" },
            new Category { Name = "Communication", Slug = "communication" },
            new Category { Name = "Technology", Slug = "technology" },
            new Category { Name = "Security", Slug = "security" },
            new Category { Name = "History", Slug = "history" }
        };

        db.Categories.AddRange(categories);
        await db.SaveChangesAsync(cancellationToken);

        var bySlug = categories.ToDictionary(c => c.Slug, c => c.Id);

        var books = new[]
        {
            NewBook("The Power of Habit", "Charles Duhigg", 15.00m, null, "psychology",
                "Why we do what we do in life and business.",
                "Investigates the science of habit formation in our lives, companies, and societies, for better or worse, and how to reshape them.",
                "English", 400, new DateOnly(2012, 2, 28), "Random House", true, 24, 1),

            NewBook("Sapiens: A Brief History of Humankind", "Yuval Noah Harari", 20.00m, null, "history",
                "A brief history of how one species came to rule the planet.",
                "Traces the cognitive, agricultural and scientific revolutions that carried Homo sapiens from a mid-sized ape to the dominant species, and asks what that cost.",
                "English", 498, new DateOnly(2014, 2, 10), "Harvill Secker", true, 18, 2),

            NewBook("The Psychology of Money", "Morgan Housel", 25.00m, null, "finance",
                "Timeless lessons on wealth, greed, and happiness.",
                "Short stories about how people behave with money, and how behavioural bias shapes financial outcomes.",
                "English", 256, new DateOnly(2020, 9, 8), "Harriman House", true, 30, 3),

            NewBook("Atomic Habits", "James Clear", 13.00m, null, "self-help",
                "Tiny changes, remarkable results.",
                "A practical framework for forming good habits, breaking bad ones, and mastering the compound effect of daily choices.",
                "English", 320, new DateOnly(2018, 10, 16), "Avery", true, 40, 4),

            NewBook("The Midnight Library", "Matt Haig", 10.00m, 15.00m, "fiction",
                "A novel about choices, regrets, and second chances in life.",
                "The Midnight Library tells the story of Nora, who explores different versions of her life through a magical library.\n\nEach choice leads to a new reality, showing that no life is perfect.\n\nThe novel highlights themes of regret, hope, and self-acceptance.",
                "English", 304, new DateOnly(2020, 8, 13), "Canongate Books", true, 12, 5),

            NewBook("Deep Work", "Cal Newport", 9.00m, null, "productivity",
                "Rules for focused success in a distracted world.",
                "Strategies for training attention, producing meaningful work, and protecting deep concentration from interruption.",
                "English", 304, new DateOnly(2016, 1, 5), "Grand Central Publishing", true, 22, 6),

            NewBook("The Art of War", "Sun Tzu", 18.00m, null, "classics",
                "Ancient strategy text on conflict and positioning.",
                "Concise chapters on maneuver, deception, readiness, terrain, and leadership, studied worldwide for centuries.",
                "English", null, null, "Dover Publications", true, 9, 7),

            NewBook("Thinking in Systems", "Donella H. Meadows", 16.00m, null, "science",
                "A primer on systemic behavior and leverage points.",
                "Introduces stocks, flows, delays, boundaries, and feedback loops, and shows how thoughtful intervention can reshape outcomes.",
                "English", 240, new DateOnly(2008, 12, 3), "Chelsea Green Publishing", true, 15, 8),

            NewBook("Leaders Eat Last", "Simon Sinek", 7.00m, null, "leadership",
                "Why some teams pull together and others don't.",
                "Explores psychological safety and trust as foundations for courageous leadership and cohesive organizations.",
                "English", 368, new DateOnly(2014, 1, 7), "Portfolio", true, 26, 9),

            NewBook("How to Find Out Anything", "Don MacLeod", 5.00m, null, "research",
                "A practical playbook for sharper research habits.",
                "Methods for validating sources, cross-checking claims, and building reliable answers under time pressure.",
                "English", 196, new DateOnly(2016, 4, 1), "Prentice Hall", true, 3, 10),

            NewBook("Own Your Time", "Andy Hill", 14.00m, null, "productivity",
                "Structured habits for aligning time with priorities.",
                "Frameworks for planning, budgeting energy, and building routines so long-term goals survive busy weeks.",
                "English", null, null, null, false, 17, 11),

            NewBook("The Four Agreements", "Don Miguel Ruiz", 22.00m, null, "spirituality",
                "Four simple agreements for personal freedom.",
                "Toltec-inspired commitments to truthful speech, resilience against misreading, curiosity, and always doing one's best.",
                "English", 160, new DateOnly(1997, 11, 7), "Amber-Allen Publishing", false, 20, 12),

            NewBook("Think Again", "Adam Grant", 27.00m, null, "psychology",
                "The power of knowing what you don't know.",
                "Encourages rethinking identities, debating like a scientist, and turning disagreement into constructive learning.",
                "English", 320, new DateOnly(2021, 2, 2), "Viking", false, 14, 13),

            NewBook("The Let Them Theory", "Mel Robbins & Sawyer Robbins", 17.00m, null, "self-help",
                "Boundaries, agency, and emotional clarity.",
                "A contemporary guide to reclaiming bandwidth by letting outcomes belong to others when they are beyond your control.",
                "English", null, new DateOnly(2024, 12, 24), "Hay House", false, 21, 14),

            NewBook("Digital Body Language", "Erica Dhawan", 23.00m, null, "communication",
                "Clarity and trust across digital channels.",
                "How timing, punctuation, mediums, and follow-ups signal intent, and how leaders can tune those signals for cohesion.",
                "English", 304, new DateOnly(2021, 5, 11), "St. Martin's Press", false, 11, 15),

            NewBook("Think Faster, Talk Smarter", "Matt Abrahams", 4.00m, null, "communication",
                "Spontaneous communication, without the filler panic.",
                "Structured prompts and drills for structuring answers, handling Q&A, and speaking clearly when you are put on the spot.",
                "English", 288, new DateOnly(2023, 9, 26), "Simon & Schuster", false, 33, 16),

            NewBook("Emotional Intelligence", "Daniel Goleman", 24.00m, null, "psychology",
                "A foundational look at empathy and self-regulation.",
                "Surveys neuroscience and workplace research to argue that EQ complements IQ for durable performance and relationships.",
                "English", 384, new DateOnly(1995, 9, 1), "Bantam Books", false, 19, 17),

            NewBook("Memory Improvement", "David Valadez", 15.00m, null, "self-help",
                "Practical mnemonic routines for recall.",
                "Exercises spanning visualization, chunking, and spaced repetition, designed as a compact training workbook.",
                "English", 224, null, null, false, 28, 18),

            NewBook("Silicon Empires", "Nick Srnicek", 7.00m, null, "technology",
                "Platform capitalism and techno-political economy.",
                "Maps how extraction, interoperability, and market concentration shape today's digital infrastructures.",
                "English", 416, null, null, false, 16, 19),

            NewBook("Understanding Cyber Warfare", "Christopher Whyte & Brian M. Mazanec", 13.00m, null, "security",
                "Actors, doctrines, and conflict in cyberspace.",
                "A survey of strategic thought and case patterns that help analysts reason about escalation and deterrence in the digital domain.",
                "English", 280, new DateOnly(2018, 11, 6), "Routledge", false, 13, 20)
        };

        var entities = books.Select(seed => new Book
        {
            Title = seed.Title,
            Author = seed.Author,
            Price = seed.Price,
            ListPrice = seed.ListPrice,
            CategoryId = bySlug[seed.CategorySlug],
            ShortDescription = seed.ShortDescription,
            Description = seed.Description,
            Language = seed.Language,
            PageCount = seed.PageCount,
            PublishedOn = seed.PublishedOn,
            Publisher = seed.Publisher,
            CoverImagePath = seed.CoverImagePath,
            IsBestseller = seed.IsBestseller,
            StockQuantity = seed.StockQuantity
        }).ToArray();

        db.Books.AddRange(entities);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded {CategoryCount} categories and {BookCount} books.", categories.Length, entities.Length);
    }

    private static async Task SeedIdentityAsync(IServiceProvider provider, ILogger logger, CancellationToken cancellationToken)
    {
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = provider.GetRequiredService<IConfiguration>();

        const string adminRole = "Admin";
        if (!await roleManager.RoleExistsAsync(adminRole))
        {
            await roleManager.CreateAsync(new IdentityRole(adminRole));
        }

        var email = configuration["Seed:AdminEmail"];
        var password = configuration["Seed:AdminPassword"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "No admin account seeded. Set Seed:AdminEmail and Seed:AdminPassword with user-secrets to create one " +
                "(see README, section 'Admin area').");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = "Store administrator",
                EmailConfirmed = true
            };

            var created = await userManager.CreateAsync(admin, password);
            if (!created.Succeeded)
            {
                logger.LogError("Could not create the admin account: {Errors}",
                    string.Join(" ", created.Errors.Select(e => e.Description)));
                return;
            }
        }

        if (!await userManager.IsInRoleAsync(admin, adminRole))
        {
            await userManager.AddToRoleAsync(admin, adminRole);
        }

        logger.LogInformation("Admin account ready for {Email}.", email);
    }

    private static BookSeed NewBook(
        string title,
        string author,
        decimal price,
        decimal? listPrice,
        string categorySlug,
        string shortDescription,
        string description,
        string? language,
        int? pageCount,
        DateOnly? publishedOn,
        string? publisher,
        bool isBestseller,
        int stock,
        int coverNumber)
    {
        return new BookSeed(
            Title: title,
            Author: author,
            Price: price,
            ListPrice: listPrice,
            CategorySlug: categorySlug,
            ShortDescription: shortDescription,
            Description: description,
            Language: language,
            PageCount: pageCount,
            PublishedOn: publishedOn,
            Publisher: publisher,
            IsBestseller: isBestseller,
            StockQuantity: stock,
            CoverImagePath: $"/img/figma/cover-grid-{coverNumber:00}.png");
    }

    /// <summary>Seed shape: the same fields as a book, plus the category slug used to resolve the foreign key.</summary>
    private sealed record BookSeed(
        string Title,
        string Author,
        decimal Price,
        decimal? ListPrice,
        string CategorySlug,
        string ShortDescription,
        string Description,
        string? Language,
        int? PageCount,
        DateOnly? PublishedOn,
        string? Publisher,
        bool IsBestseller,
        int StockQuantity,
        string CoverImagePath);
}
