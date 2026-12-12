using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkinPazar.Web.Models;
using SkinPazar.Web.Services;

namespace SkinPazar.Web.Controllers;

[Route("hesap")]
public sealed class AccountController(AccountService account) : Controller
{
    [HttpGet("giris")]
    public IActionResult Login(string? returnUrl) =>
        User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Market")
            : View(new LoginForm { ReturnUrl = returnUrl });

    [HttpPost("giris")]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid)
            return View(form);

        var result = await account.LoginAsync(form);
        if (result.Succeeded)
            return Url.IsLocalUrl(form.ReturnUrl)
                ? LocalRedirect(form.ReturnUrl!) : RedirectToAction("Index", "Market");

        ModelState.AddModelError("", !result.IsLockedOut ? "E-posta adresi veya parola hatalı."
            : await account.IsDeactivatedAsync(form.Email)
                ? "Bu hesap yönetici tarafından pasifleştirildi."
                : "Çok fazla giriş denemesi yapıldı. Birkaç dakika sonra tekrar deneyin.");
        return View(form);
    }

    [HttpGet("kayit")]
    public IActionResult Register() => User.Identity?.IsAuthenticated == true
        ? RedirectToAction("Index", "Market") : View(new RegisterForm());

    [HttpPost("kayit")]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        if (!ModelState.IsValid)
            return View(form);

        var errors = await account.RegisterAsync(form);
        if (errors.Count == 0)
            return RedirectToAction("Index", "Market");

        foreach (var error in errors)
            ModelState.AddModelError("", error);
        return View(form);
    }

    [Authorize, HttpPost("cikis")]
    public async Task<IActionResult> Logout()
    {
        await account.LogoutAsync();
        return RedirectToAction("Index", "Market");
    }

    [HttpGet("erisilemez")]
    public IActionResult Denied()
    {
        Response.StatusCode = 403;
        return View();
    }
}
