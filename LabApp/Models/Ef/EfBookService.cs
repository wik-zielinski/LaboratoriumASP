using Microsoft.EntityFrameworkCore;

namespace LabApp.Models.Ef;

public class EfBookService(AppDbContext db) : IBookService
{
    public async Task<PagedResult<Book>> GetPageAsync(
        int page,
        int pageSize,
        string? search = null,
        string? sort = "title",
        string? dir = "asc")
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        IQueryable<Book> q = db.Books.AsNoTracking();

        // Zadanie 2: filtrowanie po tytule LUB numerze ISBN po stronie bazy (IQueryable)
        if (!string.IsNullOrWhiteSpace(search))
        {
            q = q.Where(b => b.Title.Contains(search) || b.Isbn.Contains(search));
        }

        var total = await q.CountAsync();

        // Zadanie 1: sortowanie wyłącznie przez LINQ (bez budowania surowego SQL)
        var desc = string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);

        q = (sort?.ToLowerInvariant(), desc) switch
        {
            ("price", false) => q.OrderBy(b => (double)b.Price),
            ("price", true)  => q.OrderByDescending(b => (double)b.Price),
            ("date", false)  => q.OrderBy(b => b.PublicationDate),
            ("date", true)   => q.OrderByDescending(b => b.PublicationDate),
            (_, true)        => q.OrderByDescending(b => b.Title),
            _                => q.OrderBy(b => b.Title)
        };

        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<Book>(items, page, pageSize, total);
    }

    public async Task<Book?> GetByIdAsync(int id)
    {
        return await db.Books.FindAsync(id);
    }

    public async Task<Book> AddAsync(Book book)
    {
        db.Books.Add(book);
        await db.SaveChangesAsync();
        return book;
    }

    public async Task<bool> UpdateAsync(Book book)
    {
        var existing = await db.Books.FindAsync(book.Id);
        if (existing is null) return false;

        db.Entry(existing).CurrentValues.SetValues(book);
        db.Entry(existing).Property(b => b.CreatedBy).IsModified = false;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var book = await db.Books.FindAsync(id);
        if (book is null) return false;

        db.Books.Remove(book);
        await db.SaveChangesAsync();
        return true;
    }
    
    public async Task<bool> IsbnExistsAsync(string isbn, int? excludeId = null)
    {
        return await db.Books.AnyAsync(b =>
            b.Isbn == isbn && (!excludeId.HasValue || b.Id != excludeId.Value));
    }
}