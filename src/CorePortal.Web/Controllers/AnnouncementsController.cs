using CorePortal.Web.Data;
using CorePortal.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CorePortal.Web.Controllers;

// Topluluk duyurularının arama, listeleme ve detay görüntüleme işlemlerini yürütür.
public class AnnouncementsController : Controller
{
    private readonly ApplicationDbContext _context;

    public AnnouncementsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? q)
    {
        q = PortalText.Search(q);
        ViewBag.Query = q;

        var query = _context.Announcements
            .AsNoTracking()
            .Include(x => x.Author)
            .AsQueryable();

        if (q is not null)
        {
            var pattern = PortalText.Pattern(q);
            query = query.Where(x => EF.Functions.ILike(x.Title, pattern) || EF.Functions.ILike(x.Content, pattern));
        }

        var duyurular = await query
            .OrderByDescending(x => x.PublishedAt)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        return View(duyurular);
    }

    public async Task<IActionResult> Details(int id)
    {
        var duyuru = await _context.Announcements
            .AsNoTracking()
            .Include(x => x.Author)
            .FirstOrDefaultAsync(x => x.Id == id);

        return duyuru is null ? NotFound() : View(duyuru);
    }
}
