using System.Text;
using LabApp.Filters;
using LabApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LabApp.Controllers;

[MeasureTime]
[ServiceFilter(typeof(LogActionFilter))]
public class BookController(IBookService service, IAuthorizationService authorizationService) : Controller
{
// (0) GET /Book/Hello - zwykły tekst
    [SecondActionFilter("Filtr-A", Order = 1)]
    [SecondActionFilter("Filtr-B", Order = 2)]
    [MeasureTime(Order = 3)]
    public IActionResult Hello() => Content("Witaj w BookStore!", "text/plain; charset=utf-8");
    
    // GET /Book/Status?code=418 - dowolny kod statusu
    public IActionResult Status(int code = 200) => StatusCode(code);
    
    // GET /Book/Details/3 - widok
    [HttpGet("Book/Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var book = await service.GetByIdAsync(id);
        if (book is null) return NotFound();
        return View(book);
    }
    
    // (1) query string:  /Book/Echo?name=Ala&count=3
    public IActionResult Echo([FromQuery] string name = "nieznajomy", [FromQuery] int count = 1) =>
        Content(string.Join("\n", Enumerable.Repeat($"Cześć, {name}!", Math.Clamp(count, 1, 20))));

    // (2) zmienna ścieżki:  /Book/Square/7   (segment {id} z domyślnej trasy)
    public IActionResult Square(int id) => Content($"{id}^2 = {id * id}");
    
    // (3) ciało żądania JSON:  POST /Book/Import
    [HttpPost]
    public IActionResult Import([FromBody] BookDto dto) =>
        Json(new { received = dto.Title, dto.Isbn, dto.Price });

    // (4) surowy obiekt Request
    public IActionResult Inspect()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Method: {Request.Method}");
        sb.AppendLine($"Path:   {Request.Path}{Request.QueryString}");
        foreach (var h in Request.Headers) sb.AppendLine($"{h.Key}: {h.Value}");
        return Content(sb.ToString(), "text/plain; charset=utf-8");
    }
    
    // (5) Akcja Sum(int a, int b)
    public IActionResult Sum(int a, int b)
    {
        int result = a + b;
        return Content(result.ToString());
    }
    
    // (6) Akcja zwracająca nagłówek User-Agent
    [HttpGet]
    public IActionResult UserAgent()
    {
        var userAgent = Request.Headers.UserAgent.ToString();
        return Content ($"Twój User-Agent to: {userAgent}");
    }
    
    // (7) Akcja zwracająca status ok i aktualną date i czas
    [HttpGet]
    public IActionResult Health()
    {
        return Json(new { status = "ok", time = DateTime.Now });
    }
    
    // GET /Book?page=1&pageSize=5&search=...
    [HttpGet]
    public async Task<IActionResult> Index(
        int page = 1,
        int pageSize = 5,
        string? search = null,
        string? sort = "title",
        string? dir = "asc")
    {
        var result = await service.GetPageAsync(page, pageSize, search, sort, dir);
        ViewBag.Search = search;
        ViewBag.Sort = sort;
        ViewBag.Dir = dir;
        return View(result);
    }
    
    // GET /Book/Create
    [HttpGet]
    [Authorize]
    public IActionResult Create()
    {
        return View(new BookFormViewModel());
    }

    // POST /Book/Create
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookFormViewModel vm)
    {
        if (await service.IsbnExistsAsync(vm.Isbn))
        {
            ModelState.AddModelError(nameof(vm.Isbn), "Książka o podanym numerze ISBN już istnieje.");
        }

        if (!ModelState.IsValid)
        {
            return View(vm);
        }

        var book = new Book
        {
            Title = vm.Title,
            Author = vm.Author,
            PublicationDate = vm.PublicationDate,
            Price = vm.Price,
            NumPages = vm.NumPages,
            Isbn = vm.Isbn,
            CreatedBy = User.Identity?.Name
        };
        
        await service.AddAsync(book);
        TempData["Success"] = $"Dodano książkę „{book.Title}”.";
        return RedirectToAction(nameof(Index)); // PRG
    }

    public async Task<IActionResult> ByYear(int year)
    {
        var result = await service.GetPageAsync(1, 100);
        var books = result.Items
            .Where(b => b.PublicationDate.HasValue && b.PublicationDate.Value.Year == year)
            .ToList();

        return View("Index", new PagedResult<Book>(books, 1, Math.Max(1, books.Count), books.Count));
    }

    public async Task<IActionResult> ByIsbn(string isbn)
    {
        var result = await service.GetPageAsync(1, 100);
        var book = result.Items.FirstOrDefault(b => b.Isbn.Replace("-", "") == isbn);

        if (book is null) return NotFound();

        return RedirectToAction(nameof(Details), new { id = book.Id });
    }

    public IActionResult Boom() => throw new InvalidOperationException("Celowy wyjątek");

    // GET /Book/Delete/3
    [HttpGet]
    [Authorize(Policy = "CanDeleteBooks")]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await service.GetByIdAsync(id);
        if (book is null) return NotFound();
        return View(book);
    }
    
    // POST /Book/Delete/3
    [HttpPost, ActionName("Delete")]
    [Authorize(Policy = "CanDeleteBooks")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var deleted = await service.DeleteAsync(id);
        if (!deleted) return NotFound();

        TempData["Success"] = "Usunięto książkę.";
        return RedirectToAction(nameof(Index));
    }
    
    // GET /Book/Edit/3
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Edit(int id)
    {
        var book = await service.GetByIdAsync(id);
        if (book is null) return NotFound();

        var auth = await authorizationService.AuthorizeAsync(User, book, "BookOwner");
        if (!auth.Succeeded) return Forbid();

        var vm = new BookFormViewModel
        {
            Id = book.Id,
            Title = book.Title,
            Author = book.Author,
            PublicationDate = book.PublicationDate,
            Price = book.Price,
            NumPages = book.NumPages,
            Isbn = book.Isbn
        };

        return View(vm);
    }

    // POST /Book/Edit/3
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        var existing = await service.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var auth = await authorizationService.AuthorizeAsync(User, existing, "BookOwner");
        if (!auth.Succeeded) return Forbid();

        if (await service.IsbnExistsAsync(vm.Isbn, excludeId: id))
        {
            ModelState.AddModelError(nameof(vm.Isbn), "Inna książka ma już ten numer ISBN.");
        }

        if (!ModelState.IsValid)
        {
            return View(vm);
        }

        var book = new Book
        {
            Id = vm.Id,
            Title = vm.Title,
            Author = vm.Author,
            PublicationDate = vm.PublicationDate,
            Price = vm.Price,
            NumPages = vm.NumPages,
            Isbn = vm.Isbn
        };

        var updated = await service.UpdateAsync(book);
        if (!updated) return NotFound();

        TempData["Success"] = $"Zaktualizowano książkę „{book.Title}”.";
        return RedirectToAction(nameof(Index)); // PRG
    }
    
    // GET: /Book/Xss?comment=...&unsafeMode=false
    [HttpGet]
    public IActionResult Xss(string? comment, bool unsafeMode = false)
    {
        ViewBag.Comment = comment;
        ViewBag.Unsafe = unsafeMode;
        return View();
    }
}
