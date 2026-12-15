using Bookipedia.Infrastructure.Data;
using Bookipedia.Infrastructure.Identity;
using Bookipedia.Domain.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Bookipedia.Tests;

/// <summary>An isolated SQLite database per test, held in memory for the life of the connection.</summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<BookipediaDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new BookipediaDbContext(options);
        Context.Database.EnsureCreated();
    }

    public BookipediaDbContext Context { get; }

    public BookipediaDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<BookipediaDbContext>()
            .UseSqlite(_connection)
            .Options;

        return new BookipediaDbContext(options);
    }

    public ApplicationUser SeedUser(string id = "user-1")
    {
        var user = new ApplicationUser
        {
            Id = id,
            UserName = $"{id}@example.com",
            NormalizedUserName = $"{id}@EXAMPLE.COM",
            Email = $"{id}@example.com",
            NormalizedEmail = $"{id}@EXAMPLE.COM",
            FullName = "Test Reader"
        };

        Context.Users.Add(user);
        Context.SaveChanges();
        return user;
    }

    public Book SeedBook(decimal price = 10m, int stock = 5, bool bestseller = false, string title = "Test Book")
    {
        var category = Context.Categories.FirstOrDefault(c => c.Name == "Test")
                       ?? new Category { Name = "Test", Slug = "test" };

        if (category.Id == 0)
        {
            Context.Categories.Add(category);
        }

        var book = new Book
        {
            Title = title,
            Author = "Test Author",
            Category = category,
            Price = price,
            ShortDescription = "Short",
            Description = "Long",
            StockQuantity = stock,
            IsBestseller = bestseller,
            CoverImagePath = "/img/figma/cover-grid-01.png"
        };

        Context.Books.Add(book);
        Context.SaveChanges();
        return book;
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
