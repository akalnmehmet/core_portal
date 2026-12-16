using CorePortal.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CorePortal.Web.Controllers;

// Eski /account/... adreslerini ders yaklaşımındaki /Identity/Account/... sayfalarına yönlendirir.
[Route("account")]
public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountController(SignInManager<ApplicationUser> signInManager)
    {
        _signInManager = signInManager;
    }

    [HttpGet("denied")]
    public IActionResult Denied() => RedirectToPage("/Account/AccessDenied", new { area = "Identity" });

    [HttpGet("register")]
    public IActionResult Register(string? returnUrl = null) =>
        RedirectToPage("/Account/Register", new { area = "Identity", returnUrl });

    [HttpGet("login")]
    public IActionResult Login(string? returnUrl = null) =>
        RedirectToPage("/Account/Login", new { area = "Identity", returnUrl });

    [Authorize, HttpPost("logout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(string? returnUrl = null)
    {
        await _signInManager.SignOutAsync();
        return LocalRedirect(!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }
}
