using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkinPazar.Web.Models;
using SkinPazar.Web.Services;

namespace SkinPazar.Web.Controllers;

[Authorize, Route("takaslar")]
public sealed class TradesController(TradeService trades, UserManager<AppUser> users) : Controller
{
    private string UserId => users.GetUserId(User)!;

    [HttpGet]
    public async Task<IActionResult> Index(string? recipientId) =>
        View(await trades.BrowseAsync(UserId, new TradeForm { RecipientId = recipientId }));

    [HttpPost("gonder")]
    public async Task<IActionResult> Send([Bind(Prefix = "Form")] TradeForm form)
    {
        if (ModelState.IsValid)
        {
            var error = await trades.SendAsync(UserId, form);
            if (error is null)
                return Finish(null, "Takas teklifi gönderildi.");
            ModelState.AddModelError("", error);
        }
        return View(nameof(Index), await trades.BrowseAsync(UserId, form));
    }

    [HttpPost("{id:int}/kabul")]
    public async Task<IActionResult> Accept(int id) =>
        Finish(await trades.AcceptAsync(UserId, id), "Takas tamamlandı. Eşyalar el değiştirdi.");

    [HttpPost("{id:int}/reddet")]
    public async Task<IActionResult> Reject(int id) =>
        Finish(await trades.RejectAsync(UserId, id), "Takas teklifi reddedildi.");

    [HttpPost("{id:int}/iptal")]
    public async Task<IActionResult> Cancel(int id) =>
        Finish(await trades.CancelAsync(UserId, id), "Takas teklifi iptal edildi.");

    private IActionResult Finish(string? error, string success)
    {
        TempData[error is null ? "Success" : "Error"] = error ?? success;
        return RedirectToAction(nameof(Index));
    }
}
