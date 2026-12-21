using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using LabApp.Areas.Gravity.Data;
using LabApp.Areas.Gravity.Models;
using Microsoft.AspNetCore.Authorization;

namespace LabApp.Areas.Gravity.Controllers
{
    [Area("Gravity")]
    public class BooksController : Controller
    {
        private readonly GravityContext _context;

        public BooksController(GravityContext context)
        {
            _context = context;
        }

        // GET: Gravity/Books
        public async Task<IActionResult> Index(int page = 1, string? search = null)
        {
            const int pageSize = 20;
            IQueryable<Book> q = _context.Books.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = $"%{search.Trim()}%";
                q = q.Where(b => EF.Functions.Like(b.Title!, pattern) ||
                                 b.Authors.Any(a => EF.Functions.Like(a.AuthorName!, pattern)));
            }

            var total = await q.CountAsync();
            page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));

            var items = await q
                .Include(b => b.Language)
                .Include(b => b.Publisher)
                .Include(b => b.Authors)
                .OrderBy(b => b.Title).ThenBy(b => b.BookId)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .AsSplitQuery()
                .ToListAsync();

            ViewBag.Search = search;
            return View(new LabApp.Models.PagedResult<Book>(items, page, pageSize, total));
        }

        // GET: Gravity/Book/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Books
                .AsNoTrackingWithIdentityResolution()
                .Include(b => b.Language)
                .Include(b => b.Publisher)
                .Include(b => b.Authors).ThenInclude(a => a.Books)
                .AsSplitQuery()
                .FirstOrDefaultAsync(m => m.BookId == id);

            if (book == null)
            {
                return NotFound();
            }
            
            var orderStats = await _context.Books
                .AsNoTracking()
                .Where(b => b.BookId == id)
                .Select(b => new
                {
                    Count = b.OrderLines.Count,
                    AvgPrice = b.OrderLines.Average(ol => ol.Price)
                })
                .FirstOrDefaultAsync();

            ViewBag.OrderCount = orderStats?.Count ?? 0;
            ViewBag.AvgOrderPrice = orderStats?.AvgPrice;
            return View(book);
        }

        // GET: Gravity/Books/Create
        [Authorize(Policy = "GravityWrite")]
        public IActionResult Create()
        {
            PopulateLanguageList();
            return View();
        }

        // POST: Gravity/Books/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "GravityWrite")]
        public async Task<IActionResult> Create(
            [Bind("Title,Isbn13,LanguageId,NumPages,PublicationDate,PublisherId")] Book book,
            int[] AuthorIds)
        {
            if (book.PublisherId is int pid && !await _context.Publishers.AnyAsync(p => p.PublisherId == pid))
                ModelState.AddModelError(nameof(Book.PublisherId), "Wybrany wydawca nie istnieje");

            var authors = await LoadAndValidateAuthorsAsync(AuthorIds);

            if (ModelState.IsValid)
            {
                foreach (var author in authors)
                    book.Authors.Add(author);

                _context.Add(book);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            PopulateLanguageList(book.LanguageId);
            await LoadPublisherNameAsync(book.PublisherId);
            ViewBag.SelectedAuthors = authors;
            return View(book);
        }

        // GET: Gravity/Books/Edit/5
        [Authorize(Policy = "GravityWrite")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var book = await _context.Books
                .Include(b => b.Authors)
                .FirstOrDefaultAsync(b => b.BookId == id);

            if (book == null) return NotFound();

            PopulateLanguageList(book.LanguageId);
            await LoadPublisherNameAsync(book.PublisherId);
            return View(book);
        }

        // POST: Gravity/Books/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "GravityWrite")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("BookId,Title,Isbn13,LanguageId,NumPages,PublicationDate,PublisherId")] Book book,
            int[] AuthorIds)
        {
            if (id != book.BookId) return NotFound();

            if (book.PublisherId is int pid && !await _context.Publishers.AnyAsync(p => p.PublisherId == pid))
                ModelState.AddModelError(nameof(Book.PublisherId), "Wybrany wydawca nie istnieje");

            var authors = await LoadAndValidateAuthorsAsync(AuthorIds);

            if (ModelState.IsValid)
            {
                var existing = await _context.Books
                    .Include(b => b.Authors)
                    .FirstOrDefaultAsync(b => b.BookId == id);

                if (existing == null) return NotFound();

                existing.Title = book.Title;
                existing.Isbn13 = book.Isbn13;
                existing.LanguageId = book.LanguageId;
                existing.NumPages = book.NumPages;
                existing.PublicationDate = book.PublicationDate;
                existing.PublisherId = book.PublisherId;

                existing.Authors.Clear();
                foreach (var author in authors)
                    existing.Authors.Add(author);

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            book.Authors = authors;
            PopulateLanguageList(book.LanguageId);
            await LoadPublisherNameAsync(book.PublisherId);
            ViewBag.SelectedAuthors = authors;
            return View(book);
        }
        
        // GET: Gravity/Book/Delete/5
        [Authorize(Policy = "GravityWrite")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Books
                .Include(b => b.Language)
                .Include(b => b.Publisher)
                .FirstOrDefaultAsync(m => m.BookId == id);
            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }

        // POST: Gravity/Book/Delete/5
        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        [Authorize(Policy = "GravityWrite")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var book = await _context.Books.Include(b => b.Authors).FirstOrDefaultAsync(b => b.BookId == id);
            if (book == null) return NotFound();
            book.Authors.Clear();                 // usuwa powiązania w book_author
            _context.Books.Remove(book);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)             // order_line → book: zamawianej książki baza nie pozwoli usunąć
            {
                TempData["Error"] = $"Nie można usunąć książki „{book.Title}” – występuje w zamówieniach.";
                return RedirectToAction(nameof(Details), new { id });
            }
            return RedirectToAction(nameof(Index));
        }

        private bool BookExists(int id)
        {
            return _context.Books.Any(e => e.BookId == id);
        }
        
        private void PopulateLanguageList(int? languageId = null)
        {
            ViewData["LanguageId"] = new SelectList(
                _context.BookLanguages.AsNoTracking().OrderBy(l => l.LanguageName),
                "LanguageId", "LanguageName", languageId);
        }

        private async Task LoadPublisherNameAsync(int? publisherId)
        {
            if (publisherId is int pid)
            {
                ViewBag.PublisherName = await _context.Publishers
                    .AsNoTracking()
                    .Where(p => p.PublisherId == pid)
                    .Select(p => p.PublisherName)
                    .FirstOrDefaultAsync();
            }
        }
        
        [HttpPost]
        [Authorize(Policy = "GravityWrite")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveAuthor(int bookId, int authorId)
        {
            var book = await _context.Books
                .Include(b => b.Authors)
                .FirstOrDefaultAsync(b => b.BookId == bookId);

            if (book == null) return NotFound();

            var author = book.Authors.FirstOrDefault(a => a.AuthorId == authorId);
            if (author != null)
            {
                book.Authors.Remove(author);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Odpięto autora „{author.AuthorName}”.";
            }

            return RedirectToAction(nameof(Edit), new { id = bookId });
        }
        
        private async Task<List<Author>> LoadAndValidateAuthorsAsync(int[]? authorIds)
        {
            var distinctIds = (authorIds ?? Array.Empty<int>()).Distinct().ToArray();
            if (distinctIds.Length == 0) return new List<Author>();

            var authors = await _context.Authors
                .Where(a => distinctIds.Contains(a.AuthorId))
                .OrderBy(a => a.AuthorName)
                .ToListAsync();

            if (authors.Count != distinctIds.Length)
                ModelState.AddModelError("AuthorIds", "Co najmniej jeden z wybranych autorów nie istnieje.");

            return authors;
        }
    }
}
