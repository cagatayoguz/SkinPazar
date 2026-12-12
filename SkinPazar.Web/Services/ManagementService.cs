using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SkinPazar.Web.Data;
using SkinPazar.Web.Models;

namespace SkinPazar.Web.Services;

// Yönetici paneli: kasa ve kullanıcı CRUD işlemleri. Listeleme view ve sorgularla,
// ekleme/güncelleme/silme stored procedure'lerle yapılır. Kullanıcı ekleme, parolanın
// güvenle özetlenmesi için ASP.NET Identity üzerinden yapılır.
public sealed class ManagementService(MarketDbContext db, IHttpContextAccessor http, UserManager<AppUser> users)
{
    public static IReadOnlyList<string> RoleNames { get; } = [Roles.Member, Roles.Admin];

    public string Actor => http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    // ------------------------------------------------------------- Kasalar
    public async Task<IReadOnlyList<CaseAdminRow>> CasesAsync() =>
        await db.Database.SqlQuery<CaseAdminRow>($"""
            SELECT k.id AS "Id", k.name AS "Name", k.price AS "Price", k.color AS "Color", k.is_active AS "IsActive",
                   (SELECT count(*) FROM skin_pazar.kasa_icerikleri AS c WHERE c.case_id = k.id) AS "SkinCount",
                   (SELECT count(*) FROM skin_pazar.kasa_acilislari AS o WHERE o.case_id = k.id) AS "OpeningCount"
            FROM skin_pazar.kasalar AS k
            ORDER BY k.is_active DESC, k.price, k.name
            """).ToListAsync();

    public async Task<CaseEditPage?> CaseEditorAsync(int? id)
    {
        var skins = await SkinsAsync();
        if (id is null)
            return new(null, new CaseForm { SkinIds = skins.Select(s => s.Id).ToArray(), Weights = new int[skins.Count] }, skins, 0);

        var item = await db.Cases.AsNoTracking().Include(c => c.Contents).SingleOrDefaultAsync(c => c.Id == id);
        if (item is null)
            return null;

        var form = new CaseForm
        {
            Name = item.Name, Description = item.Description, Price = item.Price, Color = item.Color, IsActive = item.IsActive,
            SkinIds = skins.Select(s => s.Id).ToArray(),
            Weights = skins.Select(s => item.Contents.FirstOrDefault(c => c.SkinId == s.Id)?.Weight ?? 0).ToArray()
        };
        var openings = await db.CaseOpenings.LongCountAsync(o => o.CaseId == item.Id);
        return new(item.Id, form, skins, openings);
    }

    public async Task<IReadOnlyList<Skin>> SkinsAsync() =>
        await db.Skins.AsNoTracking().Include(s => s.Rarity).Include(s => s.Category)
            .OrderByDescending(s => s.Rarity.SortOrder).ThenBy(s => s.Name).ToListAsync();

    public Task<string?> SaveCaseAsync(int? id, CaseForm form)
    {
        var skins = form.SkinIds ?? Array.Empty<int>();
        var weights = form.Weights ?? Array.Empty<int>();
        var description = form.Description ?? "";
        return id is null
            ? MarketService.ExecuteAsync(db, $"""
                CALL skin_pazar.kasa_ekle({Actor}, {form.Name}, {description}, {form.Price}, {form.Color},
                                          {form.IsActive}, {skins}, {weights})
                """)
            : MarketService.ExecuteAsync(db, $"""
                CALL skin_pazar.kasa_guncelle({Actor}, {id.Value}, {form.Name}, {description}, {form.Price}, {form.Color},
                                              {form.IsActive}, {skins}, {weights})
                """);
    }

    public Task<string?> DeleteCaseAsync(int id) =>
        MarketService.ExecuteAsync(db, $"CALL skin_pazar.kasa_sil({Actor}, {id})");

    // ---------------------------------------------------------- Kullanıcılar
    public async Task<IReadOnlyList<UserRow>> UsersAsync() =>
        await db.Database.SqlQuery<UserRow>($"""
            SELECT kullanici_id AS "Id", gorunen_ad AS "DisplayName", eposta AS "Email", roller AS "RoleNames",
                   bakiye AS "Balance", esya_sayisi AS "ItemCount", aktif AS "IsActive", gecmisi_var AS "HasHistory"
            FROM skin_pazar.v_kullanici_listesi
            ORDER BY aktif DESC, gorunen_ad
            """).ToListAsync();

    public async Task<UserRow?> UserAsync(string id) =>
        (await UsersAsync()).FirstOrDefault(u => u.Id == id);

    public Task<string?> UpdateUserAsync(string id, UserEditForm form) =>
        MarketService.ExecuteAsync(db, $"CALL skin_pazar.kullanici_guncelle({Actor}, {id}, {form.DisplayName}, {form.Role})");

    public Task<string?> SetUserActiveAsync(string id, bool active) =>
        MarketService.ExecuteAsync(db, $"CALL skin_pazar.kullanici_durum_degistir({Actor}, {id}, {active})");

    public Task<string?> DeleteUserAsync(string id) =>
        MarketService.ExecuteAsync(db, $"CALL skin_pazar.kullanici_sil({Actor}, {id})");

    public async Task<IReadOnlyList<string>> CreateUserAsync(UserCreateForm form)
    {
        if (!RoleNames.Contains(form.Role))
            return ["Geçerli bir rol seçin."];

        await using var transaction = await db.Database.BeginTransactionAsync();
        var email = form.Email.Trim();
        var user = new AppUser { Email = email, UserName = email, DisplayName = form.DisplayName.Trim(), EmailConfirmed = true };
        try
        {
            var result = await users.CreateAsync(user, form.Password);
            if (result.Succeeded)
                result = await users.AddToRoleAsync(user, form.Role);
            if (!result.Succeeded)
                return result.Errors.Select(error => error.Description).ToArray();
            await transaction.CommitAsync();
            return [];
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return ["Bu e-posta adresi zaten kullanılıyor."];
        }
    }
}
