using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using LabApp.Areas.Gravity.Data;
using LabApp.Areas.Gravity.Models;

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

        // GET: Gravity/Book/Create
        public IActionResult Create()
        {
            PopulateSelectLists();
            return View();
        }

        // POST: Gravity/Book/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Isbn13,LanguageId,NumPages,PublicationDate,PublisherId")] Book book)
        {
            if (ModelState.IsValid)
            {
                _context.Add(book);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            PopulateSelectLists();
            return View(book);
        }

        // GET: Gravity/Book/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Books
                .Include(b => b.Authors)
                .FirstOrDefaultAsync(b => b.BookId == id);
            
            if (book == null)
            {
                return NotFound();
            }
            PopulateSelectLists();
            return View(book);
        }

        // POST: Gravity/Book/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("BookId,Title,Isbn13,LanguageId,NumPages,PublicationDate,PublisherId")] Book book)
        {
            if (id != book.BookId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(book);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BookExists(book.BookId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            book.Authors = await _context.Books
                .AsNoTracking()
                .Where(b => b.BookId == id)
                .SelectMany(b => b.Authors)
                .ToListAsync();
            ViewData["LanguageId"] = new SelectList(_context.BookLanguages, "LanguageId", "LanguageId", book.LanguageId);
            ViewData["PublisherId"] = new SelectList(_context.Publishers, "PublisherId", "PublisherId", book.PublisherId);
            return View(book);
        }

        // GET: Gravity/Book/Delete/5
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
        
        private void PopulateSelectLists(int? languageId = null, int? publisherId = null)
        {
            ViewData["LanguageId"] = new SelectList(
                _context.BookLanguages.AsNoTracking().OrderBy(l => l.LanguageName),
                "LanguageId", "LanguageName", languageId);

            ViewData["PublisherId"] = new SelectList(
                _context.Publishers.AsNoTracking().OrderBy(p => p.PublisherName),
                "PublisherId", "PublisherName", publisherId);
        }
        
        [HttpPost]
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
    }
}
