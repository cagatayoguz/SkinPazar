using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkinPazar.Web.Models;
using SkinPazar.Web.Services;

namespace SkinPazar.Web.Controllers;

[Authorize, Route("envanter")]
public sealed class InventoryController(MarketService market, UserManager<AppUser> users) : Controller
{
    private string UserId => users.GetUserId(User)!;

    [HttpGet]
    public async Task<IActionResult> Index() => View(await market.InventoryAsync(UserId));

    [HttpPost("{itemId:int}/ilan-ver")]
    public async Task<IActionResult> List(int itemId, decimal? price) =>
        Finish(ModelState.IsValid && price.HasValue
            ? await market.CreateListingAsync(UserId, itemId, price.Value)
            : "Geçerli bir ilan fiyatı girin.", "İlan yayına alındı.");

    [HttpPost("ilan/{listingId:int}/duzenle")]
    public async Task<IActionResult> Edit(int listingId, decimal? price) =>
        Finish(ModelState.IsValid && price.HasValue
            ? await market.EditListingAsync(UserId, listingId, price.Value)
            : "Geçerli bir ilan fiyatı girin.", "İlan fiyatı güncellendi.");

    [HttpPost("ilan/{listingId:int}/kaldir")]
    public async Task<IActionResult> Remove(int listingId) =>
        Finish(await market.RemoveListingAsync(UserId, listingId), "İlan kaldırıldı.");

    private IActionResult Finish(string? error, string success)
    {
        TempData[error is null ? "Success" : "Error"] = error ?? success;
        return RedirectToAction(nameof(Index));
    }
}
