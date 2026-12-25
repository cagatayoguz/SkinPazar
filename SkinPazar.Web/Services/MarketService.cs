using Microsoft.EntityFrameworkCore;
using Npgsql;
using SkinPazar.Web.Data;
using SkinPazar.Web.Models;

namespace SkinPazar.Web.Services;

public sealed class MarketService(MarketDbContext db)
{
    public async Task<MarketPage> BrowseAsync(MarketFilter filter, bool valid, string? userId)
    {
        var categories = await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        var weapons = await db.Skins.Where(skin => skin.WeaponType != null &&
                (!filter.CategoryId.HasValue || skin.CategoryId == filter.CategoryId))
            .Select(skin => skin.WeaponType!).Distinct().OrderBy(name => name).ToListAsync();
        var rarities = await db.Rarities.AsNoTracking().OrderBy(r => r.SortOrder).ToListAsync();
        var favorites = userId is null ? new HashSet<int>()
            : (await db.Favorites.Where(f => f.UserId == userId).Select(f => f.SkinId).ToListAsync()).ToHashSet();
        var summary = await SummaryAsync(db);
        if (!valid)
            return new(filter, [], categories, rarities, favorites, summary, weapons);

        var query = db.Listings.AsNoTracking()
            .Include(l => l.Item).ThenInclude(i => i.Skin).ThenInclude(s => s.Category)
            .Include(l => l.Item).ThenInclude(i => i.Skin).ThenInclude(s => s.Rarity)
            .Where(l => l.Status == Listing.Active);

        if (!string.IsNullOrWhiteSpace(filter.Query))
        {
            var escaped = filter.Query.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            query = query.Where(l => EF.Functions.ILike(l.Item.Skin.Name, "%" + escaped + "%"));
        }
        if (filter.CategoryId.HasValue)
            query = query.Where(l => l.Item.Skin.CategoryId == filter.CategoryId);
        if (!string.IsNullOrWhiteSpace(filter.WeaponType))
            query = query.Where(listing => listing.Item.Skin.WeaponType == filter.WeaponType);
        if (filter.RarityId.HasValue)
            query = query.Where(l => l.Item.Skin.RarityId == filter.RarityId);
        if (Ui.Conditions.FirstOrDefault(c => c.Code == filter.Condition) is { } condition)
        {
            var (min, max) = (condition.MinWear, condition.MaxWear);
            query = max == 1m
                ? query.Where(l => l.Item.Wear >= min && l.Item.Wear <= max)
                : query.Where(l => l.Item.Wear >= min && l.Item.Wear < max);
        }
        if (filter.FavoritesOnly && userId is not null)
            query = query.Where(l => db.Favorites.Any(f => f.UserId == userId && f.SkinId == l.Item.SkinId));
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
            "wear-asc" => query.OrderBy(l => l.Item.Wear),
            "rarity-desc" => query.OrderByDescending(l => l.Item.Skin.Rarity.SortOrder),
            _ => query.OrderByDescending(l => l.CreatedAt)
        };
        return new(filter, await sorted.ThenBy(l => l.Id).ToListAsync(), categories, rarities, favorites, summary, weapons);
    }

    public Task<int?> ResolveLegacySkinAsync(int skinId) => db.Database.SqlQuery<int?>($"""
        SELECT yeni_skin_id AS "Value"
        FROM skin_pazar.cs2_demo_eslemeleri WHERE eski_skin_id = {skinId}
        """).SingleOrDefaultAsync();

    public async Task<SkinPage?> SkinAsync(int skinId, string? userId)
    {
        var skin = await db.Skins.AsNoTracking().Include(s => s.Category).Include(s => s.Rarity)
            .SingleOrDefaultAsync(s => s.Id == skinId);
        if (skin is null)
            return null;

        var stats = (await db.Database.SqlQuery<SkinStats>($"""
            SELECT items_in_circulation AS "ItemsInCirculation", active_listings AS "ActiveListings",
                   lowest_price AS "LowestPrice", sales_count AS "SalesCount",
                   avg_sale_price AS "AvgSalePrice", last_sale_at AS "LastSaleAt"
            FROM skin_pazar.v_skin_istatistikleri WHERE skin_id = {skinId}
            """).ToListAsync()).SingleOrDefault() ?? new SkinStats();

        var listings = await db.Listings.AsNoTracking()
            .Include(l => l.Item).ThenInclude(i => i.Skin).ThenInclude(s => s.Category)
            .Include(l => l.Item).ThenInclude(i => i.Skin).ThenInclude(s => s.Rarity)
            .Where(l => l.Status == Listing.Active && l.Item.SkinId == skinId)
            .OrderBy(l => l.Price).ThenBy(l => l.Id).ToListAsync();

        var history = await db.Sales.AsNoTracking()
            .Where(s => s.Listing.Item.SkinId == skinId)
            .OrderBy(s => s.CreatedAt).ThenBy(s => s.Id)
            .Select(s => new PricePoint(s.CreatedAt, s.Listing.Price, s.Listing.Item.Wear))
            .ToListAsync();

        var cases = await CaseService.OddsAsync(db, skinId: skinId);
        var favorite = userId is not null && await db.Favorites.AnyAsync(f => f.UserId == userId && f.SkinId == skinId);
        return new(skin, stats, listings, history, cases, favorite);
    }

    public async Task<IReadOnlyList<InventoryRow>> InventoryAsync(string userId) =>
        await db.InventoryItems.AsNoTracking()
            .Where(i => i.OwnerId == userId)
            .Include(i => i.Skin).ThenInclude(s => s.Category)
            .Include(i => i.Skin).ThenInclude(s => s.Rarity)
            .Include(i => i.Listings.Where(l => l.Status == Listing.Active))
            .OrderByDescending(i => i.Skin.Rarity.SortOrder).ThenBy(i => i.Skin.Name).ThenBy(i => i.Id)
            .Select(i => new InventoryRow(i, i.Listings.SingleOrDefault(l => l.Status == Listing.Active)))
            .ToListAsync();

    public Task<string?> CreateListingAsync(string sellerId, int itemId, decimal price) =>
        ExecuteAsync(db, $"CALL skin_pazar.ilan_olustur({itemId}, {sellerId}, {price})");

    public Task<string?> EditListingAsync(string sellerId, int listingId, decimal price) =>
        ExecuteAsync(db, $"CALL skin_pazar.ilan_yonet({listingId}, {sellerId}, {price})");

    public Task<string?> RemoveListingAsync(string sellerId, int listingId) =>
        ExecuteAsync(db, $"CALL skin_pazar.ilan_yonet({listingId}, {sellerId}, NULL::numeric)");

    public Task<string?> BuyAsync(string buyerId, int listingId, decimal displayedPrice) =>
        ExecuteAsync(db, $"CALL skin_pazar.ilan_satin_al({listingId}, {buyerId}, {displayedPrice})");

    public Task<(bool Value, string? Error)> ToggleFavoriteAsync(string userId, int skinId) =>
        ScalarAsync<bool>(db, $"SELECT skin_pazar.favori_degistir({userId}, {skinId}) AS \"Value\"");

    public Task<(decimal Value, string? Error)> ClaimRewardAsync(string userId) =>
        ScalarAsync<decimal>(db, $"SELECT skin_pazar.gunluk_odul_al({userId}) AS \"Value\"");

    public async Task<HistoryPage> HistoryAsync(string userId)
    {
        var sales = await db.Sales.AsNoTracking()
            .Where(s => s.BuyerId == userId || s.Listing.SellerId == userId)
            .Include(s => s.Listing).ThenInclude(l => l.Item).ThenInclude(i => i.Skin).ThenInclude(s => s.Rarity)
            .OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id).ToListAsync();

        var movements = await db.BalanceMovements.AsNoTracking().Where(m => m.UserId == userId)
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id).ToListAsync();

        var openings = await db.CaseOpenings.AsNoTracking().Where(o => o.UserId == userId)
            .Include(o => o.Case)
            .Include(o => o.Item).ThenInclude(i => i.Skin).ThenInclude(s => s.Rarity)
            .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id).ToListAsync();

        return new(sales, movements, openings, userId);
    }

    internal static async Task<MarketSummary> SummaryAsync(MarketDbContext db) =>
        (await db.Database.SqlQuery<MarketSummary>($"""
            SELECT user_count AS "UserCount", item_count AS "ItemCount",
                   active_listing_count AS "ActiveListingCount", sale_count AS "SaleCount",
                   sales_volume AS "SalesVolume", commission_total AS "CommissionTotal",
                   case_opening_count AS "CaseOpeningCount", case_revenue AS "CaseRevenue",
                   pending_trade_count AS "PendingTradeCount", total_balance AS "TotalBalance"
            FROM skin_pazar.v_pazar_ozeti
            """).ToListAsync()).Single();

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

    // Değer döndüren veritabanı fonksiyonlarını çağırır; RAISE mesajlarını Türkçeye çevirir.
    internal static async Task<(T Value, string? Error)> ScalarAsync<T>(MarketDbContext db, FormattableString query)
    {
        try
        {
            var rows = await db.Database.SqlQuery<T>(query).ToListAsync();
            return (rows.Single(), null);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.RaiseException
            && Messages.TryGetValue(exception.MessageText, out var description))
        {
            return (default!, description);
        }
    }

    private static readonly IReadOnlyDictionary<string, string> Messages = new Dictionary<string, string>
    {
        ["top_up_invalid_selection"] = "Geçerli bir KP paketi ve demo kartı seçin.",
        ["top_up_request_conflict"] = "Bu yükleme isteği daha önce kullanıldı.",
        ["top_up_balance_limit"] = "Bu paketin yüklenmesi bakiye sınırını aşar.",
        ["invalid_price"] = "Fiyat 0,01 ile 9.999.999.999,99 KP arasında olmalı ve en fazla iki ondalık basamak içermeli.",
        ["item_not_owned"] = "Bu eşya envanterinizde bulunmuyor.",
        ["item_listed"] = "Eşya ilanda. Bu işlem için önce ilanı kaldırın.",
        ["listing_unavailable"] = "İlan artık aktif değil veya bu ilanı değiştirme yetkiniz yok.",
        ["own_listing"] = "Kendi ilanınızı satın alamazsınız.",
        ["price_changed"] = "İlan fiyatı değişti. Güncel fiyatı kontrol edip tekrar deneyin.",
        ["insufficient_balance"] = "Sanal bakiyeniz bu işlem için yetersiz.",
        ["invalid_trade"] = "Takas için başka bir kullanıcı ve iki farklı eşya seçin.",
        ["trade_ownership_changed"] = "Eşyalardan birinin sahibi değişti. Takas yapılamadı.",
        ["trade_duplicate"] = "Aynı eşyalar için bekleyen bir teklifiniz var.",
        ["trade_unavailable"] = "Teklif artık beklemede değil veya bu teklif üzerinde işlem yetkiniz yok.",
        ["case_unavailable"] = "Bu kasa artık açılamıyor.",
        ["case_empty"] = "Bu kasanın içeriği henüz tanımlanmamış.",
        ["reward_claimed"] = "Bugünkü ödülünüzü zaten aldınız. Yarın tekrar gelin!",
        ["reward_unavailable"] = "Günlük ödül şu anda alınamıyor.",
        ["skin_unavailable"] = "Bu skin artık katalogda bulunmuyor.",
        ["invalid_rate"] = "Komisyon oranı %0 ile %50 arasında ve en fazla iki ondalık basamaklı olmalı.",
        ["invalid_reward"] = "Ödül tutarları 0 ile 10.000 KP arasında olmalı.",
        ["ad_gerekli"] = "Ad alanı boş bırakılamaz.",
        ["ad_cok_uzun"] = "Girilen ad izin verilen uzunluktan fazla.",
        ["kategori_adi_kullaniliyor"] = "Bu adı taşıyan bir kategori zaten var.",
        ["kategori_bulunamadi"] = "Kategori bulunamadı. Listeyi yenileyip tekrar deneyin.",
        ["kategori_kullaniliyor"] = "Bu kategoriye bağlı skinler var. Önce bu skinlerin kategorisini değiştirin.",
        ["skin_adi_kullaniliyor"] = "Bu adı taşıyan bir skin zaten var.",
        ["skin_bulunamadi"] = "Skin bulunamadı. Listeyi yenileyip tekrar deneyin.",
        ["skin_kullaniliyor"] = "Bu skin envanterde, bir kasada veya işlem geçmişinde kullanıldığı için silinemez.",
        ["kategori_veya_nadirlik_yok"] = "Seçtiğiniz kategori veya nadirlik artık mevcut değil.",
        ["gecersiz_skin_bilgisi"] = "Skin bilgileri geçersiz. Ad ve görsel seçimini kontrol edin.",
        ["kasa_adi_kullaniliyor"] = "Bu adı taşıyan bir kasa zaten var.",
        ["kasa_bulunamadi"] = "Kasa bulunamadı. Listeyi yenileyip tekrar deneyin.",
        ["kasa_acilmis"] = "Bu kasa daha önce açıldığı için silinemez; geçmiş kayıtlar korunur. Kasayı pasifleştirebilirsiniz.",
        ["kasa_icerigi_bos"] = "Aktif bir kasada en az bir skin bulunmalı (ağırlığı 0'dan büyük).",
        ["gecersiz_kasa_icerigi"] = "Kasa içeriği geçersiz. Ağırlıklar 0 veya pozitif tam sayı olmalı.",
        ["gecersiz_kasa_fiyati"] = "Kasa fiyatı 0,01 ile 1.000.000 KP arasında ve en fazla iki ondalık basamaklı olmalı.",
        ["gecersiz_renk"] = "Renk #rrggbb biçiminde olmalı.",
        ["kullanici_bulunamadi"] = "Kullanıcı bulunamadı.",
        ["gecersiz_gorunen_ad"] = "Görünen ad 2–50 karakter olmalı.",
        ["rol_bulunamadi"] = "Seçilen rol bulunamadı.",
        ["son_yonetici"] = "Sistemde en az bir aktif yönetici kalmalı. Önce başka bir kullanıcıyı yönetici yapın.",
        ["kendi_hesabiniz"] = "Kendi hesabınızı pasifleştiremez veya silemezsiniz.",
        ["kullanici_gecmisi_var"] = "Bu kullanıcının işlem geçmişi olduğu için silinemez; kayıtlar korunur. Hesabı pasifleştirebilirsiniz.",
        ["gecersiz_tarih_araligi"] = "Başlangıç tarihi bitişten sonra olamaz ve aralık en fazla 1 yıl olabilir.",
        ["gecersiz_adet"] = "Listelenecek kayıt sayısı 1 ile 100 arasında olmalı."
    };

    internal static string? Translate(PostgresException exception) =>
        exception.SqlState == PostgresErrorCodes.RaiseException && Messages.TryGetValue(exception.MessageText, out var text)
            ? text : null;
}
