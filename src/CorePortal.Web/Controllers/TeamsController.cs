using CorePortal.Web.Data;
using CorePortal.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CorePortal.Web.Controllers;

// Ar-Ge takımlarının listelenmesi, detay sayfası ve üye başvuru formunu yöneten denetleyici.
public class TeamsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public TeamsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? q, string? field)
    {
        q = PortalText.Search(q);
        field = PortalText.Search(field);
        ViewBag.Query = q;
        ViewBag.Field = field;

        ViewBag.Fields = await _context.Teams
            .AsNoTracking()
            .Select(x => x.Field)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync();

        var query = _context.Teams
            .AsNoTracking()
            .Include(x => x.Projects)
            .AsQueryable();

        if (q is not null)
        {
            var pattern = PortalText.Pattern(q);
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern) || EF.Functions.ILike(x.Description, pattern));
        }

        if (field is not null)
        {
            query = query.Where(x => x.Field == field);
        }

        var takimlar = await query.OrderBy(x => x.Name).ToListAsync();
        return View(takimlar);
    }

    public async Task<IActionResult> Details(int id)
    {
        var takim = await _context.Teams
            .AsNoTracking()
            .Include(x => x.Projects)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (takim is null)
        {
            return NotFound();
        }

        var userId = _userManager.GetUserId(User);
        var status = await _context.TeamApplications
            .AsNoTracking()
            .Where(x => x.TeamId == id && x.UserId == userId)
            .Select(x => (ApplicationStatus?)x.Status)
            .FirstOrDefaultAsync();

        return View(new TeamDetailsViewModel(takim, status));
    }

    [Authorize]
    public async Task<IActionResult> Apply(int id)
    {
        var takim = await _context.Teams.FindAsync(id);
        if (takim is null)
        {
            return NotFound();
        }

        var userId = _userManager.GetUserId(User)!;
        if (await _context.TeamApplications.AnyAsync(x => x.TeamId == id && x.UserId == userId))
        {
            TempData["Message"] = "Bu takıma zaten başvurdunuz. Başvuru durumunuzu aşağıda görebilirsiniz.";
            return RedirectToAction(nameof(Details), new { id });
        }

        ViewBag.Team = takim;
        return View(new TeamApplicationForm());
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply(int id, TeamApplicationForm form)
    {
        var takim = await _context.Teams.FindAsync(id);
        if (takim is null)
        {
            return NotFound();
        }

        ViewBag.Team = takim;
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var userId = _userManager.GetUserId(User)!;
        if (await _context.TeamApplications.AnyAsync(x => x.TeamId == id && x.UserId == userId))
        {
            ModelState.AddModelError("", "Bu takıma zaten başvurdunuz.");
            return View(form);
        }

        _context.TeamApplications.Add(new TeamApplication
        {
            TeamId = id,
            UserId = userId,
            Motivation = form.Motivation.Trim(),
            Skills = form.Skills.Trim()
        });

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Başvuru kaydedilemedi veya zaten mevcut.");
            return View(form);
        }

        TempData["Message"] = "Takım başvurunuz alındı.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
