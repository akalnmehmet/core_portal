using CorePortal.Web.Data;
using CorePortal.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CorePortal.Web.Controllers;

// Yönetici paneli özeti, kullanıcı listesi ve takım/proje CRUD işlemlerini yöneten denetleyici.
[Authorize(Roles = "Admin")]
[Route("admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var ozet = new AdminDashboardViewModel(
            await _context.Teams.CountAsync(),
            await _context.Projects.CountAsync(),
            await _context.EventRegistrations.CountAsync(x => x.Status == ApplicationStatus.Pending),
            await _context.TeamApplications.CountAsync(x => x.Status == ApplicationStatus.Pending));
        return View(ozet);
    }

    [HttpGet("users")]
    public async Task<IActionResult> Users()
    {
        var kullanicilar = await _userManager.Users
            .AsNoTracking()
            .OrderBy(k => k.Email)
            .Select(k => new AdminUserRow(
                string.IsNullOrWhiteSpace(k.FullName) ? "-" : k.FullName,
                k.Email ?? k.UserName ?? "-",
                string.IsNullOrWhiteSpace(k.Department) ? "-" : k.Department,
                k.EmailConfirmed))
            .ToListAsync();
        return View(kullanicilar);
    }

    [HttpGet("teams")]
    public async Task<IActionResult> Teams()
    {
        var takimlar = await _context.Teams
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync();
        return View(takimlar);
    }

    [HttpGet("teams/create")]
    public IActionResult CreateTeam() =>
        View("TeamForm", new TeamForm { FoundedYear = DateTime.UtcNow.Year });

    [HttpPost("teams/create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTeam(TeamForm form)
    {
        if (!ModelState.IsValid)
        {
            return View("TeamForm", form);
        }

        _context.Teams.Add(new Team
        {
            Name = form.Name.Trim(),
            Field = form.Field.Trim(),
            FoundedYear = form.FoundedYear,
            Description = form.Description.Trim()
        });
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Teams));
    }

    [HttpGet("teams/{id:int}/edit")]
    public async Task<IActionResult> EditTeam(int id)
    {
        var takim = await _context.Teams.FindAsync(id);
        if (takim is null)
        {
            return NotFound();
        }

        ViewBag.Id = id;
        return View("TeamForm", new TeamForm
        {
            Name = takim.Name,
            Field = takim.Field,
            FoundedYear = takim.FoundedYear,
            Description = takim.Description
        });
    }

    [HttpPost("teams/{id:int}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTeam(int id, TeamForm form)
    {
        var takim = await _context.Teams.FindAsync(id);
        if (takim is null)
        {
            return NotFound();
        }

        ViewBag.Id = id;
        if (!ModelState.IsValid)
        {
            return View("TeamForm", form);
        }

        takim.Name = form.Name.Trim();
        takim.Field = form.Field.Trim();
        takim.FoundedYear = form.FoundedYear;
        takim.Description = form.Description.Trim();
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Teams));
    }

    [HttpPost("teams/{id:int}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTeam(int id)
    {
        var takim = await _context.Teams.FindAsync(id);
        if (takim is null)
        {
            return NotFound();
        }

        _context.Teams.Remove(takim);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Teams));
    }

    [HttpGet("projects")]
    public async Task<IActionResult> Projects()
    {
        var projeler = await _context.Projects
            .AsNoTracking()
            .Include(x => x.Team)
            .OrderBy(x => x.Name)
            .ToListAsync();
        return View(projeler);
    }

    [HttpGet("projects/create")]
    public async Task<IActionResult> CreateProject()
    {
        await PopulateTeamsAsync();
        return View("ProjectForm", new ProjectForm());
    }

    [HttpPost("projects/create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProject(ProjectForm form)
    {
        if (!await _context.Teams.AnyAsync(x => x.Id == form.TeamId))
        {
            ModelState.AddModelError(nameof(form.TeamId), "Geçerli bir takım seçiniz.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateTeamsAsync();
            return View("ProjectForm", form);
        }

        _context.Projects.Add(new Project
        {
            Name = form.Name.Trim(),
            Summary = form.Summary.Trim(),
            Status = form.Status.Trim(),
            ImageUrl = string.IsNullOrWhiteSpace(form.ImageUrl) ? null : form.ImageUrl.Trim(),
            GitHubUrl = string.IsNullOrWhiteSpace(form.GitHubUrl) ? null : form.GitHubUrl.Trim(),
            TeamId = form.TeamId
        });
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Projects));
    }

    [HttpGet("projects/{id:int}/edit")]
    public async Task<IActionResult> EditProject(int id)
    {
        var proje = await _context.Projects.FindAsync(id);
        if (proje is null)
        {
            return NotFound();
        }

        ViewBag.Id = id;
        await PopulateTeamsAsync();
        return View("ProjectForm", new ProjectForm
        {
            Name = proje.Name,
            Summary = proje.Summary,
            Status = proje.Status,
            ImageUrl = proje.ImageUrl,
            GitHubUrl = proje.GitHubUrl,
            TeamId = proje.TeamId
        });
    }

    [HttpPost("projects/{id:int}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProject(int id, ProjectForm form)
    {
        var proje = await _context.Projects.FindAsync(id);
        if (proje is null)
        {
            return NotFound();
        }

        if (!await _context.Teams.AnyAsync(t => t.Id == form.TeamId))
        {
            ModelState.AddModelError(nameof(form.TeamId), "Geçerli bir takım seçiniz.");
        }

        ViewBag.Id = id;
        if (!ModelState.IsValid)
        {
            await PopulateTeamsAsync();
            return View("ProjectForm", form);
        }

        proje.Name = form.Name.Trim();
        proje.Summary = form.Summary.Trim();
        proje.Status = form.Status.Trim();
        proje.ImageUrl = string.IsNullOrWhiteSpace(form.ImageUrl) ? null : form.ImageUrl.Trim();
        proje.GitHubUrl = string.IsNullOrWhiteSpace(form.GitHubUrl) ? null : form.GitHubUrl.Trim();
        proje.TeamId = form.TeamId;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Projects));
    }

    [HttpPost("projects/{id:int}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProject(int id)
    {
        var proje = await _context.Projects.FindAsync(id);
        if (proje is null)
        {
            return NotFound();
        }

        _context.Projects.Remove(proje);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Projects));
    }

    private async Task PopulateTeamsAsync()
    {
        var takimlar = await _context.Teams
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync();
        ViewBag.Teams = new SelectList(takimlar, "Id", "Name");
    }
}
