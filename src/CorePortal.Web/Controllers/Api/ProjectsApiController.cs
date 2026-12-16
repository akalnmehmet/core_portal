using CorePortal.Web.Data;
using CorePortal.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CorePortal.Web.Controllers.Api;

// Projects varlığı için JSON formatında okuma ve Admin yetkili CRUD işlemlerini sunan REST API denetleyicisi.
[ApiController, Route("api/projects")]
public class ProjectsApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ProjectsApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var projeler = await _context.Projects
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new { x.Id, x.Name, x.Summary, x.Status, x.ImageUrl, x.GitHubUrl, x.TeamId })
            .ToListAsync();
        return Ok(projeler);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var proje = await _context.Projects
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Name, x.Summary, x.Status, x.ImageUrl, x.GitHubUrl, x.TeamId })
            .FirstOrDefaultAsync();
        return proje is null ? NotFound() : Ok(proje);
    }

    [Authorize(Roles = "Admin"), HttpPost]
    public async Task<IActionResult> Create(ProjectForm form)
    {
        if (!await _context.Teams.AnyAsync(x => x.Id == form.TeamId))
        {
            return BadRequest("Geçerli bir takım seçiniz.");
        }

        var proje = new Project
        {
            Name = form.Name.Trim(),
            Summary = form.Summary.Trim(),
            Status = form.Status.Trim(),
            ImageUrl = string.IsNullOrWhiteSpace(form.ImageUrl) ? null : form.ImageUrl.Trim(),
            GitHubUrl = string.IsNullOrWhiteSpace(form.GitHubUrl) ? null : form.GitHubUrl.Trim(),
            TeamId = form.TeamId
        };

        _context.Projects.Add(proje);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = proje.Id }, new { proje.Id });
    }

    [Authorize(Roles = "Admin"), HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProjectForm form)
    {
        var proje = await _context.Projects.FindAsync(id);
        if (proje is null)
        {
            return NotFound();
        }

        if (!await _context.Teams.AnyAsync(t => t.Id == form.TeamId))
        {
            return BadRequest("Geçerli bir takım seçiniz.");
        }

        proje.Name = form.Name.Trim();
        proje.Summary = form.Summary.Trim();
        proje.Status = form.Status.Trim();
        proje.ImageUrl = string.IsNullOrWhiteSpace(form.ImageUrl) ? null : form.ImageUrl.Trim();
        proje.GitHubUrl = string.IsNullOrWhiteSpace(form.GitHubUrl) ? null : form.GitHubUrl.Trim();
        proje.TeamId = form.TeamId;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Admin"), HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var proje = await _context.Projects.FindAsync(id);
        if (proje is null)
        {
            return NotFound();
        }

        _context.Projects.Remove(proje);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
