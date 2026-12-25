using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkinPazar.Web.Models;
using SkinPazar.Web.Services;

namespace SkinPazar.Web.Controllers;

[Authorize(Roles = Roles.Admin), Route("yonetim")]
public sealed class AdminController(CatalogService catalog, AdminService admin, ManagementService manage,
    ReportService reports, UserManager<AppUser> users) : Controller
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

    // ------------------------------------------------------------ Kasalar (C)
    [HttpGet("kasalar")]
    public async Task<IActionResult> Cases() => View(await manage.CasesAsync());

    [HttpGet("kasa/{id:int?}")]
    public async Task<IActionResult> CaseEdit(int? id)
    {
        var page = await manage.CaseEditorAsync(id);
        return page is null ? NotFound() : View(page);
    }

    [HttpPost("kasa/{id:int?}")]
    public async Task<IActionResult> CaseEdit(int? id, CaseForm form)
    {
        if (form.SkinIds.Length != form.Weights.Length)
            ModelState.AddModelError("", "Kasa içeriği okunamadı. Sayfayı yenileyip tekrar deneyin.");
        if (ModelState.IsValid)
        {
            var error = await manage.SaveCaseAsync(id, form);
            if (error is null)
            {
                TempData["Success"] = "Kasa kaydedildi.";
                return RedirectToAction(nameof(Cases));
            }
            ModelState.AddModelError("", error);
        }
        var page = await manage.CaseEditorAsync(id);
        return page is null ? NotFound() : View(page with { Form = form });
    }

    [HttpPost("kasa/{id:int}/sil")]
    public async Task<IActionResult> DeleteCase(int id)
    {
        var error = await manage.DeleteCaseAsync(id);
        TempData[error is null ? "Success" : "Error"] = error ?? "Kasa silindi.";
        return RedirectToAction(nameof(Cases));
    }

    // -------------------------------------------------------- Kullanıcılar (B)
    [HttpGet("kullanicilar")]
    public async Task<IActionResult> Users() => View(await manage.UsersAsync());

    [HttpGet("kullanici/yeni")]
    public IActionResult UserCreate() => View(new UserCreateForm());

    [HttpPost("kullanici/yeni")]
    public async Task<IActionResult> UserCreate(UserCreateForm form)
    {
        if (ModelState.IsValid)
        {
            var errors = await manage.CreateUserAsync(form);
            if (errors.Count == 0)
            {
                TempData["Success"] = "Kullanıcı eklendi. Cüzdanı veritabanı trigger'ı ile açıldı.";
                return RedirectToAction(nameof(Users));
            }
            foreach (var error in errors)
                ModelState.AddModelError("", error);
        }
        return View(form);
    }

    [HttpGet("kullanici/{id}")]
    public async Task<IActionResult> UserEdit(string id)
    {
        var user = await manage.UserAsync(id);
        if (user is null)
            return NotFound();
        var role = user.RoleNames.Contains(Roles.Admin) ? Roles.Admin : Roles.Member;
        return View(new UserEditPage(user, new UserEditForm { DisplayName = user.DisplayName, Role = role }));
    }

    [HttpPost("kullanici/{id}")]
    public async Task<IActionResult> UserEdit(string id, [Bind(Prefix = "Form")] UserEditForm form)
    {
        var user = await manage.UserAsync(id);
        if (user is null)
            return NotFound();
        if (ModelState.IsValid)
        {
            var error = await manage.UpdateUserAsync(id, form);
            if (error is null)
            {
                TempData["Success"] = "Kullanıcı güncellendi.";
                return RedirectToAction(nameof(Users));
            }
            ModelState.AddModelError("", error);
        }
        return View(new UserEditPage(user, form));
    }

    [HttpPost("kullanici/{id}/durum")]
    public async Task<IActionResult> UserStatus(string id, bool aktif)
    {
        var error = await manage.SetUserActiveAsync(id, aktif);
        TempData[error is null ? "Success" : "Error"] = error ?? (aktif ? "Hesap yeniden açıldı." : "Hesap pasifleştirildi.");
        return RedirectToAction(nameof(Users));
    }

    [HttpPost("kullanici/{id}/sil")]
    public async Task<IActionResult> DeleteUser(string id)
    {
        var error = await manage.DeleteUserAsync(id);
        TempData[error is null ? "Success" : "Error"] = error ?? "Kullanıcı silindi.";
        return RedirectToAction(nameof(Users));
    }

    // ------------------------------------------------- Raporlar (E) ve normalizasyon (D)
    [HttpGet("raporlar")]
    public async Task<IActionResult> Reports(ReportForm form) =>
        View(ModelState.IsValid ? await reports.RunAsync(form) : new ReportPage(form, ReportService.Reports, null, null, null));

    [HttpGet("normalizasyon")]
    public IActionResult Normalization() => View();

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
            RarityId = skin?.RarityId ?? 0, ImageKey = skin?.ImageKey ?? "",
            ImageUrl = skin?.ImageUrl, WeaponType = skin?.WeaponType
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
