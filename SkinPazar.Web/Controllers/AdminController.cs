using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkinPazar.Web.Models;
using SkinPazar.Web.Services;

namespace SkinPazar.Web.Controllers;

[Authorize(Roles = Roles.Admin), Route("yonetim")]
public sealed class AdminController(CatalogService catalog, AdminService admin, UserManager<AppUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await admin.DashboardAsync());

    [HttpPost("ayarlar")]
    public async Task<IActionResult> Settings([Bind(Prefix = "Settings")] SettingsForm form)
    {
        var error = ModelState.IsValid
            ? await admin.UpdateSettingsAsync(users.GetUserId(User)!, form)
            : string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
        return Finish(error, "Pazar ayarları güncellendi.");
    }

    [HttpGet("veritabani")]
    public async Task<IActionResult> Database() => View(await admin.SchemaAsync());

    [HttpGet("sql")]
    public IActionResult Sql(int? ornek, string? sorgu)
    {
        var sample = ornek is { } index && index >= 0 && index < AdminService.SampleQueries.Count
            ? AdminService.SampleQueries[index].Sql
            : string.IsNullOrWhiteSpace(sorgu) || sorgu.Length > 4000 ? AdminService.SampleQueries[0].Sql : sorgu;
        return View(new SqlPage(new SqlForm { Sql = sample }, null));
    }

    [HttpPost("sql")]
    public async Task<IActionResult> Sql([Bind(Prefix = "Form")] SqlForm form)
    {
        var result = ModelState.IsValid ? await admin.RunQueryAsync(form.Sql) : null;
        return View(new SqlPage(form, result));
    }

    [HttpGet("denetim")]
    public async Task<IActionResult> Audit(string? tablo) => View(await admin.AuditAsync(tablo));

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
            Name = skin?.Name ?? "", CategoryId = skin?.CategoryId ?? 0,
            RarityId = skin?.RarityId ?? 0, ImageKey = skin?.ImageKey ?? ""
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
        ViewData["Rarities"] = await catalog.RaritiesAsync();
        return View(nameof(SkinEdit), form);
    }

    private IActionResult Finish(string? error, string success)
    {
        TempData[error is null ? "Success" : "Error"] = error ?? success;
        return RedirectToAction(nameof(Index));
    }
}
