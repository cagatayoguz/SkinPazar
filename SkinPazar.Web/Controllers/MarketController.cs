using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkinPazar.Web.Models;
using SkinPazar.Web.Services;

namespace SkinPazar.Web.Controllers;

public sealed class MarketController(MarketService market, UserManager<AppUser> users, AccountService account) : Controller
{
    [HttpGet("/"), HttpGet("/pazar")]
    public async Task<IActionResult> Index([Bind(Prefix = "Filter")] MarketFilter filter)
    {
        if (filter.MinPrice > filter.MaxPrice)
            ModelState.AddModelError("", "Minimum fiyat maksimum fiyattan büyük olamaz.");
        if (filter.MinWear > filter.MaxWear)
            ModelState.AddModelError("", "Minimum float maksimum floattan büyük olamaz.");

        var userId = users.GetUserId(User);
        if (userId is not null)
            ViewData["WalletBalance"] = await account.GetBalanceAsync(userId);
        return View(await market.BrowseAsync(filter, ModelState.IsValid, userId));
    }

    [HttpGet("/skin/{id:int}")]
    public async Task<IActionResult> Skin(int id)
    {
        var userId = users.GetUserId(User);
        if (userId is not null)
            ViewData["WalletBalance"] = await account.GetBalanceAsync(userId);
        var page = await market.SkinAsync(id, userId);
        if (page is not null)
            return View(page);
        if (await market.ResolveLegacySkinAsync(id) is { } replacementId)
            return RedirectToAction(nameof(Skin), new { id = replacementId });
        return NotFound();
    }

    [Authorize, HttpPost("/pazar/{id:int}/satin-al")]
    public async Task<IActionResult> Buy(int id, decimal? displayedPrice, string? returnUrl)
    {
        var error = ModelState.IsValid && displayedPrice.HasValue
            ? await market.BuyAsync(users.GetUserId(User)!, id, displayedPrice.Value)
            : "İlanın güncel fiyatı okunamadı. Tekrar deneyin.";

        TempData[error is null ? "Success" : "Error"] = error ?? "Satın alma tamamlandı. Eşya envanterinize eklendi.";
        return Back(returnUrl);
    }

    [Authorize, HttpPost("/favori/{skinId:int}")]
    public async Task<IActionResult> Favorite(int skinId, string? returnUrl)
    {
        var (added, error) = await market.ToggleFavoriteAsync(users.GetUserId(User)!, skinId);
        TempData[error is null ? "Success" : "Error"] = error ?? (added ? "Favorilere eklendi." : "Favorilerden çıkarıldı.");
        return Back(returnUrl);
    }

    [Authorize, HttpPost("/gunluk-odul")]
    public async Task<IActionResult> Reward(string? returnUrl)
    {
        var (amount, error) = await market.ClaimRewardAsync(users.GetUserId(User)!);
        TempData[error is null ? "Success" : "Error"] =
            error ?? $"Günlük ödül alındı: +{Ui.Money(amount)} KP. Yarın gelmeyi unutma, seri bonusu artıyor!";
        return Back(returnUrl);
    }

    [Route("/hata")]
    public IActionResult Error() => View("~/Views/Shared/Error.cshtml");

    private IActionResult Back(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction(nameof(Index));
}
