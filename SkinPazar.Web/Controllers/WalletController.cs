using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkinPazar.Web.Models;
using SkinPazar.Web.Services;

namespace SkinPazar.Web.Controllers;

[Authorize, Route("bakiye")]
public sealed class WalletController(WalletService wallet, UserManager<AppUser> users) : Controller
{
    private string UserId => users.GetUserId(User)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var page = await wallet.GetPageAsync(UserId);
        ViewData["WalletBalance"] = page.Balance;
        return View(page);
    }

    [HttpPost("yukle")]
    public async Task<IActionResult> TopUp([Bind(Prefix = "Form")] TopUpForm form)
    {
        if (!wallet.TopUpEnabled)
            return NotFound();

        if (form.RequestId == Guid.Empty)
        {
            ModelState.Remove("Form.RequestId");
            form.RequestId = Guid.NewGuid();
            ModelState.AddModelError("", "Oturum isteği yenilendi. Lütfen tekrar onaylayın.");
        }
        if (ModelState.IsValid)
        {
            var error = await wallet.TopUpAsync(UserId, form);
            if (error is null)
            {
                TempData["Success"] = $"{Ui.Money(form.Amount)} KP yüklemesi kaydedildi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", error);
            ModelState.Remove("Form.RequestId");
            form.RequestId = Guid.NewGuid();
        }

        var page = await wallet.GetPageAsync(UserId, form);
        ViewData["WalletBalance"] = page.Balance;
        return View(nameof(Index), page);
    }
}
