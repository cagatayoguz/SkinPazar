using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkinPazar.Web.Models;
using SkinPazar.Web.Services;

namespace SkinPazar.Web.Controllers;

public sealed class MarketController(MarketService market, UserManager<AppUser> users) : Controller
{
    [HttpGet("/"), HttpGet("/pazar")]
    public async Task<IActionResult> Index([Bind(Prefix = "Filter")] MarketFilter filter)
    {
        if (filter.MinPrice > filter.MaxPrice)
            ModelState.AddModelError("", "Minimum fiyat maksimum fiyattan büyük olamaz.");
        if (filter.MinWear > filter.MaxWear)
            ModelState.AddModelError("", "Minimum float maksimum floattan büyük olamaz.");

        return View(await market.BrowseAsync(filter, ModelState.IsValid));
    }

    [Authorize, HttpPost("/pazar/{id:int}/satin-al")]
    public async Task<IActionResult> Buy(int id, decimal? displayedPrice)
    {
        var error = ModelState.IsValid && displayedPrice.HasValue
            ? await market.BuyAsync(users.GetUserId(User)!, id, displayedPrice.Value)
            : "İlanın güncel fiyatı okunamadı. Tekrar deneyin.";

        TempData[error is null ? "Success" : "Error"] = error ?? "Satın alma tamamlandı. Eşya envanterinize eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Route("/hata")]
    public IActionResult Error() => View("~/Views/Shared/Error.cshtml");
}
