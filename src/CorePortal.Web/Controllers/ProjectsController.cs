using CorePortal.Web.Data;
using CorePortal.Web.Models;
using CorePortal.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CorePortal.Web.Controllers;

// Ar-Ge projelerinin filtrelenmesi, detay sayfası ve açık kaynak GitHub depolarının listelenmesini yönetir.
public class ProjectsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly GitHubRepositoryService _gitHubService;

    public ProjectsController(ApplicationDbContext context, GitHubRepositoryService gitHubService)
    {
        _context = context;
        _gitHubService = gitHubService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken, string? q, int? teamId, string? status)
    {
        q = PortalText.Search(q);
        status = PortalText.Search(status);
        ViewBag.Query = q;
        ViewBag.TeamId = teamId;
        ViewBag.Status = status;

        ViewBag.Teams = await _context.Teams
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        ViewBag.Statuses = await _context.Projects
            .AsNoTracking()
            .Select(x => x.Status)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(cancellationToken);

        ViewBag.Repositories = await _gitHubService.GetRepositoriesAsync(cancellationToken);

        var query = _context.Projects
            .AsNoTracking()
            .Include(x => x.Team)
            .AsQueryable();

        if (q is not null)
        {
            var pattern = PortalText.Pattern(q);
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern) || EF.Functions.ILike(x.Summary, pattern));
        }

        if (teamId.HasValue)
        {
            query = query.Where(x => x.TeamId == teamId.Value);
        }

        if (status is not null)
        {
            query = query.Where(x => x.Status == status);
        }

        var projeler = await query.OrderBy(x => x.Name).ToListAsync(cancellationToken);
        return View(projeler);
    }

    public async Task<IActionResult> Details(int id)
    {
        var proje = await _context.Projects
            .AsNoTracking()
            .Include(x => x.Team)
            .FirstOrDefaultAsync(x => x.Id == id);

        return proje is null ? NotFound() : View(proje);
    }
}
