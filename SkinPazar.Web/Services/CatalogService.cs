using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SkinPazar.Web.Data;
using SkinPazar.Web.Models;

namespace SkinPazar.Web.Services;

public sealed class CatalogService(MarketDbContext db, IHttpContextAccessor http)
{
    public async Task<CatalogPage> BrowseAsync() => new(await CategoriesAsync(),
        await db.Skins.AsNoTracking().Include(s => s.Category).Include(s => s.Rarity).OrderBy(s => s.Name).ToListAsync());

    public Task<List<Category>> CategoriesAsync() =>
        db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public Task<List<Rarity>> RaritiesAsync() =>
        db.Rarities.AsNoTracking().OrderBy(r => r.SortOrder).ToListAsync();

    public Task<Category?> FindCategoryAsync(int id) => db.Categories.FindAsync(id).AsTask();
    public Task<Skin?> FindSkinAsync(int id) => db.Skins.FindAsync(id).AsTask();

    public async Task<string?> SaveCategoryAsync(Category? category, CategoryForm form)
    {
        if (category is null)
        {
            category = new Category();
            db.Categories.Add(category);
        }
        category.Name = form.Name.Trim();
        return await SaveAsync("Bu adı taşıyan bir kategori zaten var.",
            "Bu kategoriye bağlı skinler var. Önce bu skinlerin kategorisini değiştirin.");
    }

    public async Task<string?> SaveSkinAsync(Skin? skin, SkinForm form)
    {
        if (!Ui.Images.ContainsKey(form.ImageKey))
            return "Geçerli bir demo görseli seçin.";
        if (!await db.Categories.AnyAsync(c => c.Id == form.CategoryId))
            return "Seçtiğiniz kategori artık mevcut değil.";
        if (!await db.Rarities.AnyAsync(r => r.Id == form.RarityId))
            return "Seçtiğiniz nadirlik mevcut değil.";

        if (skin is null)
        {
            skin = new Skin();
            db.Skins.Add(skin);
        }
        (skin.Name, skin.CategoryId, skin.RarityId, skin.ImageKey) =
            (form.Name.Trim(), form.CategoryId, form.RarityId, form.ImageKey);
        return await SaveAsync("Bu adı taşıyan bir skin zaten var.", "Seçtiğiniz kategori veya nadirlik artık mevcut değil.");
    }

    public Task<string?> DeleteCategoryAsync(Category category)
    {
        db.Categories.Remove(category);
        return SaveAsync("", "Bu kategoriye bağlı skinler var. Önce bu skinlerin kategorisini değiştirin.");
    }

    public Task<string?> DeleteSkinAsync(Skin skin)
    {
        db.Skins.Remove(skin);
        return SaveAsync("", "Bu skin envanterde, bir kasada veya işlem geçmişinde kullanıldığı için silinemez.");
    }

    // Değişiklik, yöneticinin kimliği denetim kaydına yazılacak şekilde tek transaction'da kaydedilir.
    private async Task<string?> SaveAsync(string duplicateMessage, string referenceMessage)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            var actor = http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT skin_pazar.set_actor({actor})");
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return "Kayıt başka bir oturumda silindi. Listeyi yenileyip tekrar deneyin.";
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return duplicateMessage;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation })
        {
            return referenceMessage;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
