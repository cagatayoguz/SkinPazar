using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkinPazar.Web.Models;
using SkinPazar.Web.Services;

namespace SkinPazar.Web.Controllers;

[Authorize(Roles = Roles.Admin), Route("yonetim")]
public sealed class AdminController(CatalogService catalog) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await catalog.BrowseAsync());

    [HttpGet("kategori/{id:int?}")]
    public async Task<IActionResult> CategoryEdit(int? id)
    {
        var category = id.HasValue ? await catalog.FindCategoryAsync(id.Value) : null;
        if (id.HasValue && category is null)
            return NotFound();

        ViewData["Id"] = id;
        return View(new CategoryForm { Name = category?.Name ?? "" });
    }

    [HttpPost("kategori/{id:int?}")]
    public async Task<IActionResult> CategoryEdit(int? id, CategoryForm form)
    {
        var category = id.HasValue ? await catalog.FindCategoryAsync(id.Value) : null;
        if (id.HasValue && category is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var error = await catalog.SaveCategoryAsync(category, form);
            if (error is null)
                return Finish(null, "Kategori kaydedildi.");
            ModelState.AddModelError("", error);
        }
        ViewData["Id"] = id;
        return View(form);
    }

    [HttpPost("kategori/{id:int}/sil")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await catalog.FindCategoryAsync(id);
        return category is null ? NotFound() : Finish(await catalog.DeleteCategoryAsync(category), "Kategori silindi.");
    }

    [HttpGet("skin/{id:int?}")]
    public async Task<IActionResult> SkinEdit(int? id)
    {
        var skin = id.HasValue ? await catalog.FindSkinAsync(id.Value) : null;
        if (id.HasValue && skin is null)
            return NotFound();

        return await SkinEditorAsync(id, new SkinForm
        {
            Name = skin?.Name ?? "", CategoryId = skin?.CategoryId ?? 0, ImageKey = skin?.ImageKey ?? ""
        });
    }

    [HttpPost("skin/{id:int?}")]
    public async Task<IActionResult> SkinEdit(int? id, SkinForm form)
    {
        var skin = id.HasValue ? await catalog.FindSkinAsync(id.Value) : null;
        if (id.HasValue && skin is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var error = await catalog.SaveSkinAsync(skin, form);
            if (error is null)
                return Finish(null, "Skin kaydedildi.");
            ModelState.AddModelError("", error);
        }
        return await SkinEditorAsync(id, form);
    }

    [HttpPost("skin/{id:int}/sil")]
    public async Task<IActionResult> DeleteSkin(int id)
    {
        var skin = await catalog.FindSkinAsync(id);
        return skin is null ? NotFound() : Finish(await catalog.DeleteSkinAsync(skin), "Skin silindi.");
    }

    private async Task<IActionResult> SkinEditorAsync(int? id, SkinForm form)
    {
        ViewData["Id"] = id;
        ViewData["Categories"] = await catalog.CategoriesAsync();
        return View(nameof(SkinEdit), form);
    }

    private IActionResult Finish(string? error, string success)
    {
        TempData[error is null ? "Success" : "Error"] = error ?? success;
        return RedirectToAction(nameof(Index));
    }
}
