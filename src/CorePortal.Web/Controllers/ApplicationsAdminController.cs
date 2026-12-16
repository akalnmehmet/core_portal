using System.Data;
using CorePortal.Web.Data;
using CorePortal.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CorePortal.Web.Controllers;

// Yöneticinin etkinlik ve takım başvurularını filtreleyip onaylama/reddetme/beklemeye alma kararlarını yönetir.
[Authorize(Roles = "Admin"), Route("admin/applications")]
public class ApplicationsAdminController : Controller
{
    private readonly ApplicationDbContext _context;

    public ApplicationsAdminController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(ApplicationStatus? status)
    {
        if (!ModelState.IsValid || (status.HasValue && !Enum.IsDefined(status.Value)))
        {
            return BadRequest();
        }

        var eventQuery = _context.EventRegistrations
            .AsNoTracking()
            .Include(x => x.Event)
            .Include(x => x.User)
            .AsQueryable();

        var teamQuery = _context.TeamApplications
            .AsNoTracking()
            .Include(x => x.Team)
            .Include(x => x.User)
            .AsQueryable();

        if (status.HasValue)
        {
            eventQuery = eventQuery.Where(x => x.Status == status.Value);
            teamQuery = teamQuery.Where(x => x.Status == status.Value);
        }

        var viewModel = new ApplicationsViewModel(
            await eventQuery.OrderByDescending(x => x.AppliedAt).ToListAsync(),
            await teamQuery.OrderByDescending(x => x.AppliedAt).ToListAsync(),
            status);

        return View(viewModel);
    }

    [HttpPost("events/{id:int}/status"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EventStatus(int id, ApplicationStatus? status, ApplicationStatus? filterStatus)
    {
        if (!ModelState.IsValid || !status.HasValue || !Enum.IsDefined(status.Value))
        {
            return BadRequest();
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var kayit = await _context.EventRegistrations
            .Include(x => x.Event)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (kayit is null)
        {
            return NotFound();
        }

        if (kayit.Status == ApplicationStatus.Rejected && status != ApplicationStatus.Rejected)
        {
            var occupied = await _context.EventRegistrations
                .CountAsync(x => x.EventId == kayit.EventId && x.Status != ApplicationStatus.Rejected);

            if (occupied >= kayit.Event.Capacity)
            {
                TempData["Message"] = "Etkinlik dolu; reddedilen başvuru yeniden etkinleştirilemedi.";
                return ReturnToList(filterStatus);
            }
        }

        kayit.Status = status.Value;
        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Message"] = "Etkinlik başvurusunun durumu güncellendi.";
        }
        catch (Exception ex) when (DatabaseErrors.IsConflict(ex))
        {
            TempData["Message"] = "Başvuru başka bir işlemde değişti. Güncel durumu kontrol edip tekrar deneyin.";
        }

        return ReturnToList(filterStatus);
    }

    [HttpPost("teams/{id:int}/status"), ValidateAntiForgeryToken]
    public async Task<IActionResult> TeamStatus(int id, ApplicationStatus? status, ApplicationStatus? filterStatus)
    {
        if (!ModelState.IsValid || !status.HasValue || !Enum.IsDefined(status.Value))
        {
            return BadRequest();
        }

        var basvuru = await _context.TeamApplications.FindAsync(id);
        if (basvuru is null)
        {
            return NotFound();
        }

        basvuru.Status = status.Value;
        await _context.SaveChangesAsync();
        TempData["Message"] = "Takım başvurusunun durumu güncellendi.";
        return ReturnToList(filterStatus);
    }

    private RedirectToActionResult ReturnToList(ApplicationStatus? filterStatus) =>
        RedirectToAction(nameof(Index), new
        {
            status = filterStatus.HasValue && Enum.IsDefined(filterStatus.Value) ? filterStatus : null
        });
}
