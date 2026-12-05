using Microsoft.EntityFrameworkCore;
using Npgsql;
using SkinPazar.Web.Data;
using SkinPazar.Web.Models;

namespace SkinPazar.Web.Services;

public sealed class MarketService(MarketDbContext db)
{
    public async Task<MarketPage> BrowseAsync(MarketFilter filter, bool valid)
    {
        var categories = await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        if (!valid)
            return new(filter, [], categories);

        var query = db.Listings.AsNoTracking()
            .Include(l => l.Item).ThenInclude(i => i.Skin).ThenInclude(s => s.Category)
            .Where(l => l.Status == Listing.Active);

        if (!string.IsNullOrWhiteSpace(filter.Query))
        {
            var escaped = filter.Query.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            query = query.Where(l => EF.Functions.ILike(l.Item.Skin.Name, "%" + escaped + "%"));
        }
        if (filter.CategoryId.HasValue)
            query = query.Where(l => l.Item.Skin.CategoryId == filter.CategoryId);
        if (filter.MinPrice.HasValue)
            query = query.Where(l => l.Price >= filter.MinPrice);
        if (filter.MaxPrice.HasValue)
            query = query.Where(l => l.Price <= filter.MaxPrice);
        if (filter.MinWear.HasValue)
            query = query.Where(l => l.Item.Wear >= filter.MinWear);
        if (filter.MaxWear.HasValue)
            query = query.Where(l => l.Item.Wear <= filter.MaxWear);

        var sorted = filter.Sort switch
        {
            "price-asc" => query.OrderBy(l => l.Price),
            "price-desc" => query.OrderByDescending(l => l.Price),
            _ => query.OrderByDescending(l => l.CreatedAt)
        };
        return new(filter, await sorted.ThenBy(l => l.Id).ToListAsync(), categories);
    }

    public async Task<IReadOnlyList<InventoryRow>> InventoryAsync(string userId) =>
        await db.InventoryItems.AsNoTracking()
            .Where(i => i.OwnerId == userId)
            .Include(i => i.Skin).ThenInclude(s => s.Category)
            .Include(i => i.Listings.Where(l => l.Status == Listing.Active))
            .OrderBy(i => i.Skin.Name).ThenBy(i => i.Id)
            .Select(i => new InventoryRow(i, i.Listings.SingleOrDefault(l => l.Status == Listing.Active)))
            .ToListAsync();

    public Task<string?> CreateListingAsync(string sellerId, int itemId, decimal price) =>
        ExecuteAsync(db, $"CALL skin_pazar.create_listing({itemId}, {sellerId}, {price})");

    public Task<string?> EditListingAsync(string sellerId, int listingId, decimal price) =>
        ExecuteAsync(db, $"CALL skin_pazar.manage_listing({listingId}, {sellerId}, {price})");

    public Task<string?> RemoveListingAsync(string sellerId, int listingId) =>
        ExecuteAsync(db, $"CALL skin_pazar.manage_listing({listingId}, {sellerId}, NULL::numeric)");

    public Task<string?> BuyAsync(string buyerId, int listingId, decimal displayedPrice) =>
        ExecuteAsync(db, $"CALL skin_pazar.buy_listing({listingId}, {buyerId}, {displayedPrice})");

    public async Task<HistoryPage> HistoryAsync(string userId)
    {
        var sales = await db.Sales.AsNoTracking()
            .Where(s => s.BuyerId == userId || s.Listing.SellerId == userId)
            .Include(s => s.Listing).ThenInclude(l => l.Item).ThenInclude(i => i.Skin)
            .OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id).ToListAsync();

        var movements = await db.BalanceMovements.AsNoTracking().Where(m => m.UserId == userId)
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id).ToListAsync();

        return new(sales, movements, userId);
    }

    internal static async Task<string?> ExecuteAsync(MarketDbContext db, FormattableString command)
    {
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync(command);
            return null;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.RaiseException
            && Messages.TryGetValue(exception.MessageText, out var description))
        {
            return description;
        }
    }

    private static readonly IReadOnlyDictionary<string, string> Messages = new Dictionary<string, string>
    {
        ["invalid_price"] = "Fiyat 0,01 ile 9.999.999.999,99 KP arasında olmalı ve en fazla iki ondalık basamak içermeli.",
        ["item_not_owned"] = "Bu eşya envanterinizde bulunmuyor.",
        ["item_listed"] = "Eşya ilanda. Bu işlem için önce ilanı kaldırın.",
        ["listing_unavailable"] = "İlan artık aktif değil veya bu ilanı değiştirme yetkiniz yok.",
        ["own_listing"] = "Kendi ilanınızı satın alamazsınız.",
        ["price_changed"] = "İlan fiyatı değişti. Güncel fiyatı kontrol edip tekrar deneyin.",
        ["insufficient_balance"] = "Sanal bakiyeniz bu satın alma için yetersiz.",
        ["invalid_trade"] = "Takas için başka bir kullanıcı ve iki farklı eşya seçin.",
        ["trade_ownership_changed"] = "Eşyalardan birinin sahibi değişti. Takas yapılamadı.",
        ["trade_duplicate"] = "Aynı eşyalar için bekleyen bir teklifiniz var.",
        ["trade_unavailable"] = "Teklif artık beklemede değil veya bu teklife yanıt verme yetkiniz yok."
    };
}
