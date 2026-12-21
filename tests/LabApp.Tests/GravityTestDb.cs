using LabApp.Areas.Gravity.Data;
using LabApp.Areas.Gravity.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LabApp.Tests;

public sealed class GravityTestDb : IDisposable
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:"); // baza żyje tak długo jak połączenie

    public GravityTestDb()
    {
        _conn.Open();
        using var db = CreateContext();
        db.Database.EnsureCreated(); // schemat z modelu (tu wolno – to nie jest prawdziwa baza gravity)
        Seed(db);
    }

    public GravityContext CreateContext() =>
        new(new DbContextOptionsBuilder<GravityContext>().UseSqlite(_conn).Options);

    public static void Seed(GravityContext db)
    {
        db.Publishers.AddRange(
            new Publisher { PublisherId = 1, PublisherName = "HarperCollins" },
            new Publisher { PublisherId = 2, PublisherName = "Harpercollins Childrens Books" },
            new Publisher { PublisherId = 3, PublisherName = "Penguin Books" },
            new Publisher { PublisherId = 4, PublisherName = "Vintage" },
            new Publisher { PublisherId = 5, PublisherName = null }); // dane z gravity bywają puste
        db.Authors.AddRange(
            new Author { AuthorId = 1, AuthorName = "J.R.R. Tolkien" },
            new Author { AuthorId = 2, AuthorName = "Christopher Tolkien" },
            new Author { AuthorId = 3, AuthorName = "Stanisław Lem" },
            new Author { AuthorId = 4, AuthorName = null });
        db.SaveChanges();
    }

    public void Dispose() => _conn.Dispose();
}