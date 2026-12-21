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
    public class PublishersController : Controller
    {
        private readonly GravityContext _context;

        public PublishersController(GravityContext context)
        {
            _context = context;
        }

        // GET: Gravity/Publishers
        public async Task<IActionResult> Index(int page = 1, string? search = null)
        {
            const int pageSize = 20;
            IQueryable<Publisher> q = _context.Publishers.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = $"%{search.Trim()}%";
                q = q.Where(p => EF.Functions.Like(p.PublisherName!, pattern));
            }

            var total = await q.CountAsync();
            page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));

            var items = await q
                .OrderBy(p => p.PublisherName).ThenBy(p => p.PublisherId)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(p => new PublisherListItem(p.PublisherId, p.PublisherName, p.Books.Count))
                .ToListAsync();

            ViewBag.Search = search;
            return View(new LabApp.Models.PagedResult<PublisherListItem>(items, page, pageSize, total));
        }

        // GET: Gravity/Publishers/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var publisher = await _context.Publishers
                .FirstOrDefaultAsync(m => m.PublisherId == id);
            if (publisher == null)
            {
                return NotFound();
            }

            return View(publisher);
        }

        // GET: Gravity/Publishers/Create
        [Authorize(Policy = "GravityWrite")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Gravity/Publishers/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [Authorize(Policy = "GravityWrite")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("PublisherId,PublisherName")] Publisher publisher)
        {
            if (ModelState.IsValid)
            {
                _context.Add(publisher);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(publisher);
        }

        // GET: Gravity/Publishers/Edit/5
        [Authorize(Policy = "GravityWrite")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var publisher = await _context.Publishers.FindAsync(id);
            if (publisher == null)
            {
                return NotFound();
            }
            return View(publisher);
        }

        // POST: Gravity/Publishers/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [Authorize(Policy = "GravityWrite")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("PublisherId,PublisherName")] Publisher publisher)
        {
            if (id != publisher.PublisherId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(publisher);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PublisherExists(publisher.PublisherId))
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
            return View(publisher);
        }

        // GET: Gravity/Publishers/Delete/5
        [Authorize(Policy = "GravityWrite")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var publisher = await _context.Publishers
                .FirstOrDefaultAsync(m => m.PublisherId == id);
            if (publisher == null)
            {
                return NotFound();
            }

            return View(publisher);
        }

        // POST: Gravity/Publishers/Delete/5
        [Authorize(Policy = "GravityWrite")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var publisher = await _context.Publishers
                .FirstOrDefaultAsync(p => p.PublisherId == id);
            if (publisher != null)
            {
                _context.Publishers.Remove(publisher);
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = $"Nie można usunąć wydawcy „{publisher.PublisherName}” – występują powiązane książki.";
                return RedirectToAction(nameof(Details), new { id });
            }

            return RedirectToAction(nameof(Index));
        }

        private bool PublisherExists(int id)
        {
            return _context.Publishers.Any(e => e.PublisherId == id);
        }
    }
}
