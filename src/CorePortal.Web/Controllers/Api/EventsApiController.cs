using System.Data;
using CorePortal.Web.Data;
using CorePortal.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CorePortal.Web.Controllers.Api;

// Events varlığı için JSON formatında okuma ve Admin yetkili CRUD işlemlerini sunan REST API denetleyicisi.
[ApiController, Route("api/events")]
public class EventsApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public EventsApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var etkinlikler = await _context.Events
            .AsNoTracking()
            .OrderBy(x => x.StartsAt)
            .Select(x => new { x.Id, x.Title, x.Description, x.StartsAt, x.Location, x.Capacity, x.PosterUrl })
            .ToListAsync();
        return Ok(etkinlikler);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var etkinlik = await _context.Events
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Title, x.Description, x.StartsAt, x.Location, x.Capacity, x.PosterUrl })
            .FirstOrDefaultAsync();
        return etkinlik is null ? NotFound() : Ok(etkinlik);
    }

    [Authorize(Roles = "Admin"), HttpPost]
    public async Task<IActionResult> Create(EventForm form)
    {
        if (form.StartsAt.Kind != DateTimeKind.Utc)
        {
            return BadRequest("startsAt UTC olmalıdır.");
        }

        var etkinlik = new Event
        {
            Title = form.Title.Trim(),
            Description = form.Description.Trim(),
            StartsAt = form.StartsAt,
            Location = form.Location.Trim(),
            Capacity = form.Capacity,
            PosterUrl = string.IsNullOrWhiteSpace(form.PosterUrl) ? null : form.PosterUrl.Trim()
        };

        _context.Events.Add(etkinlik);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = etkinlik.Id }, new { etkinlik.Id });
    }

    [Authorize(Roles = "Admin"), HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, EventForm form)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var etkinlik = await _context.Events.FindAsync(id);
        if (etkinlik is null)
        {
            return NotFound();
        }

        if (form.StartsAt.Kind != DateTimeKind.Utc)
        {
            return BadRequest("startsAt UTC olmalıdır.");
        }

        var registrations = await _context.EventRegistrations
            .CountAsync(r => r.EventId == id && r.Status != ApplicationStatus.Rejected);

        if (form.Capacity < registrations)
        {
            return Conflict("Kontenjan mevcut başvuru sayısından küçük olamaz.");
        }

        etkinlik.Title = form.Title.Trim();
        etkinlik.Description = form.Description.Trim();
        etkinlik.StartsAt = form.StartsAt;
        etkinlik.Location = form.Location.Trim();
        etkinlik.Capacity = form.Capacity;
        etkinlik.PosterUrl = string.IsNullOrWhiteSpace(form.PosterUrl) ? null : form.PosterUrl.Trim();

        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return NoContent();
        }
        catch (Exception ex) when (DatabaseErrors.IsConflict(ex))
        {
            return Conflict("Etkinlik başka bir işlemde değişti. Güncel bilgileri okuyup tekrar deneyin.");
        }
    }

    [Authorize(Roles = "Admin"), HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var etkinlik = await _context.Events.FindAsync(id);
        if (etkinlik is null)
        {
            return NotFound();
        }

        _context.Events.Remove(etkinlik);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
