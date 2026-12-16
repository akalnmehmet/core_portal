using CorePortal.Web.Data;
using CorePortal.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CorePortal.Web.Controllers;

// Oturum açan kullanıcının kendi profil bilgilerini güncellemesini ve başvurularını takip etmesini sağlar.
[Authorize, Route("profile")]
public class ProfileController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProfileController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var form = new ProfileForm
        {
            FullName = user.FullName ?? "",
            Department = user.Department
        };
        return View(await BuildViewModelAsync(user, form));
    }

    [HttpPost(""), ValidateAntiForgeryToken]
    public async Task<IActionResult> Index([Bind(Prefix = "Form")] ProfileForm form)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (ModelState.IsValid)
        {
            user.FullName = form.FullName.Trim();
            user.Department = form.Department?.Trim();
            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                TempData["Message"] = "Profil bilgileriniz güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }
        }

        return View(await BuildViewModelAsync(user, form));
    }

    private async Task<ProfileViewModel> BuildViewModelAsync(ApplicationUser user, ProfileForm form)
    {
        var eventRegistrations = await _context.EventRegistrations
            .AsNoTracking()
            .Include(x => x.Event)
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.AppliedAt)
            .ToListAsync();

        var teamApplications = await _context.TeamApplications
            .AsNoTracking()
            .Include(x => x.Team)
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.AppliedAt)
            .ToListAsync();

        return new ProfileViewModel(form, user.Email ?? "", eventRegistrations, teamApplications);
    }
}
