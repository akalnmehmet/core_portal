using System.Diagnostics;
using CorePortal.Web.Data;
using CorePortal.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CorePortal.Web.Controllers;

// Ana sayfa vitrinini, Hakkımızda ekranını ve genel hata sayfasını sunan denetleyici.
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var now = DateTime.UtcNow;
        var viewModel = new HomeViewModel(
            await _context.Teams.CountAsync(),
            await _context.Projects.CountAsync(),
            await _context.Events.CountAsync(x => x.StartsAt > now),
            await _context.Announcements.AsNoTracking()
                .Include(x => x.Author)
                .OrderByDescending(x => x.PublishedAt)
                .ThenByDescending(x => x.Id)
                .Take(3)
                .ToListAsync(),
            await _context.Events.AsNoTracking()
                .Where(x => x.StartsAt > now)
                .OrderBy(x => x.StartsAt)
                .Take(3)
                .ToListAsync());

        return View(viewModel);
    }

    public IActionResult About() => View();

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
