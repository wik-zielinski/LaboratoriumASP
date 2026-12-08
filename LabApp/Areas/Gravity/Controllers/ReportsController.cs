using LabApp.Areas.Gravity.Data;
using LabApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LabApp.Areas.Gravity.Controllers;

[Area("Gravity")]
public class ReportsController(PublisherReportRepository repo, GravityContext context) : Controller
{
    // H1: Wersja ADO.NET
    // GET: /Gravity/Reports?search=harpercollins&top=20
    [HttpGet]
    public async Task<IActionResult> Index(string? search = null, int top = 20)
    {
        var stats = await repo.GetStatsAsync(search, top);
        ViewBag.Search = search;
        ViewBag.Top = Math.Clamp(top, 1, 500);
        ViewBag.Mode = "ADO.NET";
        return View(stats);
    }

    // Zadanie H2: Wersja LINQ (EF Core)
    // GET: /Gravity/Reports/IndexLinq?search=harpercollins&top=20
    [HttpGet]
    public async Task<IActionResult> IndexLinq(string? search = null, int top = 20)
    {
        top = Math.Clamp(top, 1, 500);
        string? pattern = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%";

        // Całe filtrowanie, agregacja, sortowanie i LIMIT wykonują się po stronie SQLite
        var rawStats = await context.Publishers
            .AsNoTracking()
            .Where(p => p.Books.Any())
            .Where(p => pattern == null || EF.Functions.Like(p.PublisherName!, pattern))
            .Select(p => new
            {
                p.PublisherId,
                p.PublisherName,
                BookCount = p.Books.Count(),
                FirstDate = p.Books.Min(b => b.PublicationDate),
                LastDate = p.Books.Max(b => b.PublicationDate),
                AvgPages = p.Books.Average(b => (double?)b.NumPages)
            })
            .OrderByDescending(x => x.BookCount)
            .ThenBy(x => x.PublisherName)
            .Take(top)
            .ToListAsync();

        // Mapowanie DateOnly? na rok tekstowy robimy w pamięci, żeby uniknąć problemu z translacją .Year w SQLite
        var stats = rawStats.Select(x => new PublisherStats(
            x.PublisherId,
            x.PublisherName ?? "(bez nazwy)",
            x.BookCount,
            x.FirstDate?.Year.ToString(),
            x.LastDate?.Year.ToString(),
            x.AvgPages ?? 0)).ToList();

        ViewBag.Search = search;
        ViewBag.Top = top;
        ViewBag.Mode = "EF Core (LINQ)";
        return View("Index", stats);
    }
}