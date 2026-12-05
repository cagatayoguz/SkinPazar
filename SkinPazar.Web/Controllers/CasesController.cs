using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkinPazar.Web.Models;
using SkinPazar.Web.Services;

namespace SkinPazar.Web.Controllers;

[Route("kasalar")]
public sealed class CasesController(CaseService cases, UserManager<AppUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await cases.ListAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id)
    {
        var page = await cases.DetailAsync(id);
        return page is null ? NotFound() : View(page);
    }

    [Authorize, HttpPost("{id:int}/ac")]
    public async Task<IActionResult> Open(int id)
    {
        var (openingId, error) = await cases.OpenAsync(users.GetUserId(User)!, id);
        if (error is not null)
        {
            TempData["Error"] = error;
            return RedirectToAction(nameof(Detail), new { id });
        }
        return RedirectToAction(nameof(Result), new { id = openingId });
    }

    [Authorize, HttpGet("sonuc/{id:long}")]
    public async Task<IActionResult> Result(long id)
    {
        var page = await cases.ResultAsync(id, users.GetUserId(User)!);
        return page is null ? NotFound() : View(page);
    }
}
