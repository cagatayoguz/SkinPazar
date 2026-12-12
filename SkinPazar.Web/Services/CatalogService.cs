using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SkinPazar.Web.Data;
using SkinPazar.Web.Models;

namespace SkinPazar.Web.Services;

// Katalog listelemesi EF ile okunur; ekleme, güncelleme ve silme işlemlerinin
// tamamı veritabanındaki stored procedure'ler ile yapılır.
public sealed class CatalogService(MarketDbContext db, IHttpContextAccessor http)
{
    public async Task<CatalogPage> BrowseAsync() => new(await CategoriesAsync(),
        await db.Skins.AsNoTracking().Include(s => s.Category).Include(s => s.Rarity).OrderBy(s => s.Name).ToListAsync());

    public Task<List<Category>> CategoriesAsync() =>
        db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public Task<List<Rarity>> RaritiesAsync() =>
        db.Rarities.AsNoTracking().OrderBy(r => r.SortOrder).ToListAsync();

    public Task<Category?> FindCategoryAsync(int id) => db.Categories.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id);
    public Task<Skin?> FindSkinAsync(int id) => db.Skins.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id);

    public Task<string?> SaveCategoryAsync(Category? category, CategoryForm form) => category is null
        ? MarketService.ExecuteAsync(db, $"CALL skin_pazar.kategori_ekle({Actor}, {form.Name})")
        : MarketService.ExecuteAsync(db, $"CALL skin_pazar.kategori_guncelle({Actor}, {category.Id}, {form.Name})");

    public Task<string?> DeleteCategoryAsync(Category category) =>
        MarketService.ExecuteAsync(db, $"CALL skin_pazar.kategori_sil({Actor}, {category.Id})");

    public Task<string?> SaveSkinAsync(Skin? skin, SkinForm form)
    {
        if (!Ui.Images.ContainsKey(form.ImageKey))
            return Task.FromResult<string?>("Geçerli bir demo görseli seçin.");

        int rarity = form.RarityId;
        return skin is null
            ? MarketService.ExecuteAsync(db,
                $"CALL skin_pazar.skin_ekle({Actor}, {form.Name}, {form.CategoryId}, {rarity}, {form.ImageKey})")
            : MarketService.ExecuteAsync(db,
                $"CALL skin_pazar.skin_guncelle({Actor}, {skin.Id}, {form.Name}, {form.CategoryId}, {rarity}, {form.ImageKey})");
    }

    public Task<string?> DeleteSkinAsync(Skin skin) =>
        MarketService.ExecuteAsync(db, $"CALL skin_pazar.skin_sil({Actor}, {skin.Id})");

    private string Actor => http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
}
