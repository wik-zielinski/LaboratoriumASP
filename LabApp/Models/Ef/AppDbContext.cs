using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LabApp.Models.Ef;

public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<Book> Books => Set<Book>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);
        
        mb.Entity<Book>(e =>
        {
            e.Property(x => x.Price).HasPrecision(10, 2);
            e.HasIndex(x => x.Isbn).IsUnique();
        });
        
        mb.Entity<Book>().HasData(
            new Book { Id = 1,  Title = "Solaris",             Isbn = "978-83-08-06534-1", PublicationDate = new(1961, 1, 1), NumPages = 204, Price = 39.90m, Author = "Stanisław Lem" },
            new Book { Id = 2,  Title = "Cyberiada",           Isbn = "978-83-08-06535-8", PublicationDate = new(1965, 1, 1), NumPages = 296, Price = 44.00m, Author = "Stanisław Lem" },
            new Book { Id = 3,  Title = "Lalka",               Isbn = "978-83-7327-000-8", PublicationDate = new(1890, 1, 1), NumPages = 720, Price = 29.50m, Author = "Bolesław Prus" },
            new Book { Id = 4,  Title = "Ostatnie życzenie",   Isbn = "978-83-7578-063-5", PublicationDate = new(1993, 1, 1), NumPages = 332, Price = 42.90m, Author = "Andrzej Sapkowski" },
            new Book { Id = 5,  Title = "Miecz przeznaczenia", Isbn = "978-83-7578-064-2", PublicationDate = new(1992, 1, 1), NumPages = 400, Price = 45.00m, Author = "Andrzej Sapkowski" },
            new Book { Id = 6,  Title = "Krew elfów",          Isbn = "978-83-7578-065-9", PublicationDate = new(1994, 1, 1), NumPages = 340, Price = 43.50m, Author = "Andrzej Sapkowski" },
            new Book { Id = 7,  Title = "Bajki robotów",       Isbn = "978-83-08-06536-5", PublicationDate = new(1964, 1, 1), NumPages = 224, Price = 36.00m, Author = "Stanisław Lem" },
            new Book { Id = 8,  Title = "Niezwyciężony",       Isbn = "978-83-08-06537-2", PublicationDate = new(1964, 1, 1), NumPages = 240, Price = 38.50m, Author = "Stanisław Lem" },
            new Book { Id = 9,  Title = "Dzienniki gwiazdowe", Isbn = "978-83-08-06538-9", PublicationDate = new(1957, 1, 1), NumPages = 312, Price = 41.00m, Author = "Stanisław Lem" },
            new Book { Id = 10, Title = "Zbrodnia i kara",     Isbn = "978-83-240-1234-3", PublicationDate = new(1866, 1, 1), NumPages = 544, Price = 34.90m, Author = "Fiodor Dostojewski" },
            new Book { Id = 11, Title = "Rok 1984",            Isbn = "978-83-240-1235-0", PublicationDate = new(1949, 1, 1), NumPages = 328, Price = 37.90m, Author = "George Orwell" },
            new Book { Id = 12, Title = "Diuna",               Isbn = "978-83-240-1236-7", PublicationDate = new(1965, 1, 1), NumPages = 672, Price = 59.90m, Author = "Frank Herbert" }
        );
    }
}