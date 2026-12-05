using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkinPazar.Web.Models;
using SkinPazar.Web.Services;

namespace SkinPazar.Web.Controllers;

[Authorize, Route("islem-gecmisi")]
public sealed class HistoryController(MarketService market, UserManager<AppUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await market.HistoryAsync(users.GetUserId(User)!));
}
