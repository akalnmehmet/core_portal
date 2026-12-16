using System.Data;
using CorePortal.Web.Data;
using CorePortal.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CorePortal.Web.Controllers;

// Yönetici panelindeki etkinlik ve duyuru CRUD işlemlerini yürüten denetleyici.
[Authorize(Roles = "Admin"), Route("admin")]
public class ContentAdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ContentAdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet("events")]
    public async Task<IActionResult> Events()
    {
        var etkinlikler = await _context.Events
            .AsNoTracking()
            .Include(x => x.Registrations)
            .OrderByDescending(x => x.StartsAt)
            .ToListAsync();
        return View(etkinlikler);
    }

    [HttpGet("events/create")]
    public IActionResult CreateEvent() =>
        View("EventForm", new EventEditForm { StartsAtLocal = DateTime.Now.AddDays(1) });

    [HttpPost("events/create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEvent(EventEditForm form)
    {
        if (!ModelState.IsValid)
        {
            return View("EventForm", form);
        }

        var etkinlik = new Event();
        ApplyEventForm(etkinlik, form);
        _context.Events.Add(etkinlik);
        await _context.SaveChangesAsync();
        TempData["Message"] = "Etkinlik oluşturuldu.";
        return RedirectToAction(nameof(Events));
    }

    [HttpGet("events/{id:int}/edit")]
    public async Task<IActionResult> EditEvent(int id)
    {
        var etkinlik = await _context.Events.FindAsync(id);
        if (etkinlik is null)
        {
            return NotFound();
        }

        return View("EventForm", new EventEditForm
        {
            Title = etkinlik.Title,
            Description = etkinlik.Description,
            StartsAtLocal = etkinlik.StartsAt.ToLocalTime(),
            Location = etkinlik.Location,
            Capacity = etkinlik.Capacity,
            PosterUrl = etkinlik.PosterUrl
        });
    }

    [HttpPost("events/{id:int}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditEvent(int id, EventEditForm form)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var etkinlik = await _context.Events.FindAsync(id);
        if (etkinlik is null)
        {
            return NotFound();
        }

        var occupied = await _context.EventRegistrations
            .CountAsync(x => x.EventId == id && x.Status != ApplicationStatus.Rejected);

        if (form.Capacity < occupied)
        {
            ModelState.AddModelError(nameof(form.Capacity), "Kontenjan mevcut başvuru sayısından küçük olamaz.");
        }

        if (!ModelState.IsValid)
        {
            return View("EventForm", form);
        }

        ApplyEventForm(etkinlik, form);
        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (Exception ex) when (DatabaseErrors.IsConflict(ex))
        {
            TempData["Message"] = "Etkinlik başka bir işlemde değişti. Güncel bilgileri kontrol edip tekrar deneyin.";
            return RedirectToAction(nameof(EditEvent), new { id });
        }

        TempData["Message"] = "Etkinlik güncellendi.";
        return RedirectToAction(nameof(Events));
    }

    [HttpPost("events/{id:int}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteEvent(int id)
    {
        var etkinlik = await _context.Events.FindAsync(id);
        if (etkinlik is null)
        {
            return NotFound();
        }

        _context.Events.Remove(etkinlik);
        await _context.SaveChangesAsync();
        TempData["Message"] = "Etkinlik ve bağlı başvuruları silindi.";
        return RedirectToAction(nameof(Events));
    }

    [HttpGet("announcements")]
    public async Task<IActionResult> Announcements()
    {
        var duyurular = await _context.Announcements
            .AsNoTracking()
            .Include(x => x.Author)
            .OrderByDescending(x => x.PublishedAt)
            .ToListAsync();
        return View(duyurular);
    }

    [HttpGet("announcements/create")]
    public IActionResult CreateAnnouncement() =>
        View("AnnouncementForm", new AnnouncementForm());

    [HttpPost("announcements/create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAnnouncement(AnnouncementForm form)
    {
        if (!ModelState.IsValid)
        {
            return View("AnnouncementForm", form);
        }

        _context.Announcements.Add(new Announcement
        {
            Title = form.Title.Trim(),
            Content = form.Content.Trim(),
            AuthorId = _userManager.GetUserId(User)!,
            PublishedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();
        TempData["Message"] = "Duyuru yayımlandı.";
        return RedirectToAction(nameof(Announcements));
    }

    [HttpGet("announcements/{id:int}/edit")]
    public async Task<IActionResult> EditAnnouncement(int id)
    {
        var duyuru = await _context.Announcements.FindAsync(id);
        return duyuru is null
            ? NotFound()
            : View("AnnouncementForm", new AnnouncementForm { Title = duyuru.Title, Content = duyuru.Content });
    }

    [HttpPost("announcements/{id:int}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAnnouncement(int id, AnnouncementForm form)
    {
        var duyuru = await _context.Announcements.FindAsync(id);
        if (duyuru is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View("AnnouncementForm", form);
        }

        duyuru.Title = form.Title.Trim();
        duyuru.Content = form.Content.Trim();
        await _context.SaveChangesAsync();
        TempData["Message"] = "Duyuru güncellendi.";
        return RedirectToAction(nameof(Announcements));
    }

    [HttpPost("announcements/{id:int}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAnnouncement(int id)
    {
        var duyuru = await _context.Announcements.FindAsync(id);
        if (duyuru is null)
        {
            return NotFound();
        }

        _context.Announcements.Remove(duyuru);
        await _context.SaveChangesAsync();
        TempData["Message"] = "Duyuru silindi.";
        return RedirectToAction(nameof(Announcements));
    }

    private static void ApplyEventForm(Event etkinlik, EventEditForm form)
    {
        etkinlik.Title = form.Title.Trim();
        etkinlik.Description = form.Description.Trim();
        etkinlik.StartsAt = DateTime.SpecifyKind(form.StartsAtLocal!.Value, DateTimeKind.Unspecified).ToUniversalTime();
        etkinlik.Location = form.Location.Trim();
        etkinlik.Capacity = form.Capacity;
        etkinlik.PosterUrl = string.IsNullOrWhiteSpace(form.PosterUrl) ? null : form.PosterUrl.Trim();
    }
}
