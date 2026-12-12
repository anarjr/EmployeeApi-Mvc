using System.Security.Claims;
using System.Text.Json;
using EmployeeMvc.Interfaces;
using EmployeeMvc.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeMvc.Controllers;

public class AccountController : Controller
{
    private const string AccessTokenClaim = "access_token";
    private readonly IAuthApiService _authApiService;

    public AccountController(IAuthApiService authApiService)
    {
        _authApiService = authApiService;
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        var result = await _authApiService.RegisterAsync(model);
        if (!result.Succeeded)
        {
            AddApiErrors(result.Errors);
            return View(model);
        }

        TempData["SuccessMessage"] = "Your account is ready. Sign in to continue.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        var result = await _authApiService.LoginAsync(model);
        if (!result.Succeeded || result.Token is null || result.ExpiresAt is null)
        {
            AddApiErrors(result.Errors);
            ViewData["ReturnUrl"] = returnUrl;
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, model.UserName),
            new(AccessTokenClaim, result.Token)
        };
        claims.AddRange(ReadRoleClaims(result.Token));
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = result.ExpiresAt,
                AllowRefresh = false
            });

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private void AddApiErrors(IEnumerable<string> errors)
    {
        foreach (var error in errors)
        {
            ModelState.AddModelError(string.Empty, error);
        }
    }

    private static IEnumerable<Claim> ReadRoleClaims(string token)
    {
        var parts = token.Split('.');
        if (parts.Length != 3)
        {
            return Array.Empty<Claim>();
        }

        var payload = parts[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        using var document = JsonDocument.Parse(Convert.FromBase64String(payload));
        var roleProperty = document.RootElement.EnumerateObject()
            .FirstOrDefault(property => property.Name is "role" or "roles" or "http://schemas.microsoft.com/ws/2008/06/identity/claims/role");
        if (roleProperty.Value.ValueKind == JsonValueKind.Array)
        {
            return roleProperty.Value.EnumerateArray()
                .Where(role => role.ValueKind == JsonValueKind.String)
                .Select(role => new Claim(ClaimTypes.Role, role.GetString()!))
                .ToArray();
        }

        return roleProperty.Value.ValueKind == JsonValueKind.String
            ? new[] { new Claim(ClaimTypes.Role, roleProperty.Value.GetString()!) }
            : Array.Empty<Claim>();
    }
}
