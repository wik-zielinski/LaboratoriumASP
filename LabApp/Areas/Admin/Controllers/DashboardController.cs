using LabApp.Middleware;
using LabApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LabApp.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = "AdminOnly")]
public class DashboardController : Controller
{
    private readonly RequestStats _stats;
    private readonly PublisherReportRepository _reportRepo;

    public DashboardController(RequestStats stats, PublisherReportRepository reportRepo)
    {
        _stats = stats;
        _reportRepo = reportRepo;
    }

    public IActionResult Index()
    {
        ViewBag.TotalRequests = _stats.Total;
        var topPaths = _stats.GetTopPaths(5);
        return View(topPaths);
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MergePublishers(int fromId, int toId)
    {
        try
        {
            int moved = await _reportRepo.MergePublishersAsync(fromId, toId);
            TempData["Success"] = $"Scalono wydawcę #{fromId} do #{toId}. Przeniesiono książek: {moved}.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}