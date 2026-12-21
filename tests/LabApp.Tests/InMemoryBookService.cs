using LabApp.Models;

namespace LabApp.Tests;

public class InMemoryBookService : IBookService
{
    private readonly List<Book> _books = new()
    {
        new() { Id = 1, Title = "Solaris",   Isbn = "978-83-08-06534-1", PublicationDate = new(1961, 1, 1), NumPages = 204, Price = 39.90m, Author = "Stanisław Lem" },
        new() { Id = 2, Title = "Cyberiada", Isbn = "978-83-08-06535-8", PublicationDate = new(1965, 1, 1), NumPages = 296, Price = 44.00m, Author = "Stanisław Lem" },
        new() { Id = 3, Title = "Lalka",     Isbn = "978-83-7327-000-8", PublicationDate = new(1890, 1, 1), NumPages = 720, Price = 29.50m, Author = "Bolesław Prus" }
    };

    public int Count => _books.Count;

    public Task<PagedResult<Book>> GetPageAsync(
        int page, int pageSize, string? search = null, string? sort = "title", string? dir = "asc")
    {
        IEnumerable<Book> q = _books;
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(b => b.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                             b.Isbn.Contains(search, StringComparison.OrdinalIgnoreCase));

        var list = q.ToList();
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Task.FromResult(new PagedResult<Book>(items, page, pageSize, list.Count));
    }

    public Task<Book?> GetByIdAsync(int id) =>
        Task.FromResult(_books.FirstOrDefault(b => b.Id == id));

    public Task<Book> AddAsync(Book book)
    {
        book.Id = _books.Count == 0 ? 1 : _books.Max(b => b.Id) + 1;
        _books.Add(book);
        return Task.FromResult(book);
    }

    public Task<bool> UpdateAsync(Book book)
    {
        var idx = _books.FindIndex(b => b.Id == book.Id);
        if (idx < 0) return Task.FromResult(false);
        _books[idx] = book;
        return Task.FromResult(true);
    }

    public Task<bool> DeleteAsync(int id) =>
        Task.FromResult(_books.RemoveAll(b => b.Id == id) > 0);

    public Task<bool> IsbnExistsAsync(string isbn, int? excludeId = null) =>
        Task.FromResult(_books.Any(b => b.Isbn == isbn && (!excludeId.HasValue || b.Id != excludeId.Value)));
}