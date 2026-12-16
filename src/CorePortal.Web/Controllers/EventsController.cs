using System.Data;
using CorePortal.Web.Data;
using CorePortal.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CorePortal.Web.Controllers;

// Etkinliklerin listelenmesi, detay sayfası ve kontenjan korumalı başvuru işlemlerini yönetir.
public class EventsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public EventsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? q, string? period)
    {
        q = PortalText.Search(q);
        ViewBag.Query = q;
        ViewBag.Period = period;

        var query = _context.Events.AsNoTracking();
        if (q is not null)
        {
            var pattern = PortalText.Pattern(q);
            query = query.Where(x => EF.Functions.ILike(x.Title, pattern) || EF.Functions.ILike(x.Location, pattern));
        }

        var now = DateTime.UtcNow;
        if (period == "upcoming")
        {
            query = query.Where(x => x.StartsAt > now);
        }
        else if (period == "past")
        {
            query = query.Where(x => x.StartsAt <= now);
        }

        var etkinlikler = await query.OrderBy(x => x.StartsAt).ToListAsync();
        return View(etkinlikler);
    }

    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User);
        var viewModel = await _context.Events
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new EventDetailsViewModel(
                x,
                x.Registrations.Count(r => r.Status != ApplicationStatus.Rejected),
                x.Registrations
                    .Where(r => r.UserId == userId)
                    .Select(r => (ApplicationStatus?)r.Status)
                    .FirstOrDefault()))
            .FirstOrDefaultAsync();

        return viewModel is null ? NotFound() : View(viewModel);
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(int id)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var etkinlik = await _context.Events
            .Include(x => x.Registrations)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (etkinlik is null)
        {
            return NotFound();
        }

        var userId = _userManager.GetUserId(User)!;
        var previous = etkinlik.Registrations.FirstOrDefault(x => x.UserId == userId);
        if (previous is not null)
        {
            TempData["Message"] = "Bu etkinliğe zaten başvurdunuz. Durum: " + previous.Status.Label() + ".";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (etkinlik.StartsAt <= DateTime.UtcNow)
        {
            TempData["Message"] = "Etkinlik başladığı için yeni başvuru alınmıyor.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (etkinlik.Registrations.Count(x => x.Status != ApplicationStatus.Rejected) >= etkinlik.Capacity)
        {
            TempData["Message"] = "Etkinliğin kontenjanı doldu.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _context.EventRegistrations.Add(new EventRegistration
        {
            EventId = id,
            UserId = userId
        });

        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Message"] = "Etkinlik başvurunuz alındı.";
        }
        catch (Exception ex) when (ex is DbUpdateException || DatabaseErrors.IsConflict(ex))
        {
            TempData["Message"] = "Kayıt tamamlanamadı. Lütfen yeniden deneyin.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
