using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;

namespace SkinPazar.Web.Models;

public sealed class MarketFilter
{
    [StringLength(80, ErrorMessage = "Arama metni en fazla 80 karakter olabilir.")]
    public string? Query { get; set; }
    public int? CategoryId { get; set; }
    public short? RarityId { get; set; }
    [StringLength(60)]
    public string? WeaponType { get; set; }

    [StringLength(2)]
    public string? Condition { get; set; }
    public bool FavoritesOnly { get; set; }

    [Range(typeof(decimal), "0", "9999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Minimum fiyat 0 ile 9.999.999.999,99 arasında olmalı.")]
    public decimal? MinPrice { get; set; }

    [Range(typeof(decimal), "0", "9999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Maksimum fiyat 0 ile 9.999.999.999,99 arasında olmalı.")]
    public decimal? MaxPrice { get; set; }

    [Range(typeof(decimal), "0", "1", ErrorMessage = "Minimum float 0 ile 1 arasında olmalı.")]
    public decimal? MinWear { get; set; }

    [Range(typeof(decimal), "0", "1", ErrorMessage = "Maksimum float 0 ile 1 arasında olmalı.")]
    public decimal? MaxWear { get; set; }

    public string Sort { get; set; } = "newest";
}

public sealed class LoginForm
{
    [Required(ErrorMessage = "E-posta adresinizi girin.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(256)]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = "Parolanızı girin.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public sealed class RegisterForm
{
    [Required(ErrorMessage = "Görünen adınızı girin.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Görünen ad 2–50 karakter olmalı.")]
    public string DisplayName { get; set; } = "";
    [Required(ErrorMessage = "E-posta adresinizi girin.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(256)]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = "Parola girin.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Parola 8–100 karakter olmalı.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

public sealed class TradeForm
{
    [Required(ErrorMessage = "Bir takas ortağı seçin.")]
    public string? RecipientId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Envanterinizden bir eşya seçin.")]
    public int OfferedItemId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Karşı envanterden bir eşya seçin.")]
    public int RequestedItemId { get; set; }
}

public sealed class CategoryForm
{
    [Required(ErrorMessage = "Kategori adını girin.")]
    [StringLength(60, ErrorMessage = "Kategori adı en fazla 60 karakter olabilir.")]
    public string Name { get; set; } = "";
}

public sealed class SkinForm
{
    [Required(ErrorMessage = "Skin adını girin.")]
    [StringLength(80, ErrorMessage = "Skin adı en fazla 80 karakter olabilir.")]
    public string Name { get; set; } = "";
    [Range(1, int.MaxValue, ErrorMessage = "Bir kategori seçin.")]
    public int CategoryId { get; set; }
    [Range(1, short.MaxValue, ErrorMessage = "Bir nadirlik seçin.")]
    public short RarityId { get; set; }
    [Required(ErrorMessage = "Bir demo görseli seçin.")]
    public string ImageKey { get; set; } = "";
    [StringLength(1024)]
    [RegularExpression(@"https://community[.]akamai[.]steamstatic[.]com/economy/image/[A-Za-z0-9_-]+",
        ErrorMessage = "Geçerli bir Steam CDN görseli adresi girin.")]
    public string? ImageUrl { get; set; }
    [StringLength(60)]
    public string? WeaponType { get; set; }
}

public sealed class SettingsForm
{
    [Range(typeof(decimal), "0", "50", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Komisyon oranı %0 ile %50 arasında olmalı.")]
    public decimal CommissionPercent { get; set; }

    [Range(typeof(decimal), "0.01", "10000", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Günlük ödül 0,01 ile 10.000 KP arasında olmalı.")]
    public decimal DailyReward { get; set; }

    [Range(typeof(decimal), "0", "10000", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Seri bonusu 0 ile 10.000 KP arasında olmalı.")]
    public decimal StreakBonus { get; set; }
}

public sealed class SqlForm
{
    [Required(ErrorMessage = "Bir sorgu yazın.")]
    [StringLength(4000, ErrorMessage = "Sorgu en fazla 4000 karakter olabilir.")]
    public string Sql { get; set; } = "";
}

public sealed class CaseForm
{
    [Required(ErrorMessage = "Kasa adını girin.")]
    [StringLength(60, ErrorMessage = "Kasa adı en fazla 60 karakter olabilir.")]
    public string Name { get; set; } = "";

    [StringLength(200, ErrorMessage = "Açıklama en fazla 200 karakter olabilir.")]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0.01", "1000000", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Kasa fiyatı 0,01 ile 1.000.000 KP arasında olmalı.")]
    public decimal Price { get; set; }

    [Required(ErrorMessage = "Bir renk seçin.")]
    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Renk #rrggbb biçiminde olmalı.")]
    public string Color { get; set; } = "#cab4ff";

    public bool IsActive { get; set; } = true;
    public int[] SkinIds { get; set; } = [];
    public int[] Weights { get; set; } = [];
}

public sealed class UserEditForm
{
    [Required(ErrorMessage = "Görünen adı girin.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Görünen ad 2–50 karakter olmalı.")]
    public string DisplayName { get; set; } = "";

    [Required(ErrorMessage = "Bir rol seçin.")]
    public string Role { get; set; } = Roles.Member;
}

public sealed class UserCreateForm
{
    [Required(ErrorMessage = "Görünen adı girin.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Görünen ad 2–50 karakter olmalı.")]
    public string DisplayName { get; set; } = "";

    [Required(ErrorMessage = "E-posta adresini girin.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(256)]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Parola girin.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Parola 8–100 karakter olmalı.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Bir rol seçin.")]
    public string Role { get; set; } = Roles.Member;
}

public sealed class ReportForm
{
    public string? Rapor { get; set; }
    public DateTime? Baslangic { get; set; }
    public DateTime? Bitis { get; set; }

    [Range(1, 100, ErrorMessage = "Kayıt sayısı 1 ile 100 arasında olmalı.")]
    public int? Adet { get; set; }
}

// ---------------------------------------------------------------------
// Sayfa modelleri
// ---------------------------------------------------------------------
public sealed record MarketPage(MarketFilter Filter, IReadOnlyList<Listing> Listings, IReadOnlyList<Category> Categories,
    IReadOnlyList<Rarity> Rarities, IReadOnlySet<int> FavoriteSkinIds, MarketSummary Summary, IReadOnlyList<string> WeaponTypes);
public sealed record InventoryRow(InventoryItem Item, Listing? Listing);
public sealed record TradePartner(string Id, string Name);
public sealed record TradesPage(IReadOnlyList<TradeOffer> Offers, string UserId, TradeForm Form,
    IReadOnlyList<TradePartner> Partners, IReadOnlyList<InventoryItem> OwnItems, IReadOnlyList<InventoryItem> PartnerItems);
public sealed record HistoryPage(IReadOnlyList<Sale> Sales, IReadOnlyList<BalanceMovement> Movements,
    IReadOnlyList<CaseOpening> Openings, string UserId);
public sealed record CatalogPage(IReadOnlyList<Category> Categories, IReadOnlyList<Skin> Skins);
public sealed record PricePoint(DateTime At, decimal Price, decimal Wear);
public sealed record SkinPage(Skin Skin, SkinStats Stats, IReadOnlyList<Listing> Listings,
    IReadOnlyList<PricePoint> History, IReadOnlyList<CaseOdds> Cases, bool IsFavorite);
public sealed record CaseCard(GameCase Case, IReadOnlyList<CaseOdds> Odds, long Openings);
public sealed record CasesPage(IReadOnlyList<CaseCard> Cases, IReadOnlyList<RecentDrop> Recent);
public sealed record CaseDetailPage(GameCase Case, IReadOnlyList<CaseOdds> Odds, IReadOnlyList<RecentDrop> Recent);
public sealed record CaseResultPage(CaseOpening Opening, IReadOnlyList<CaseOdds> Reel, int WinnerIndex);
public sealed record AdminDashboard(CatalogPage Catalog, MarketSummary Summary, SettingsForm Settings,
    IReadOnlyList<UserCollection> Collectors, IReadOnlyList<CategorySummary> CategoryStats);
public sealed record SchemaPage(IReadOnlyList<TableInfo> Tables, IReadOnlyList<ColumnInfo> Columns,
    IReadOnlyList<ConstraintInfo> Constraints, IReadOnlyList<IndexInfo> Indexes, IReadOnlyList<ViewInfo> Views,
    IReadOnlyList<RoutineInfo> Routines, IReadOnlyList<TriggerInfo> Triggers);
public sealed record SqlPage(SqlForm Form, QueryResult? Result);
public sealed record AuditPage(IReadOnlyList<AuditRow> Rows, string? Table, IReadOnlyList<string> Tables);
public sealed record ArtModel(string ImageKey, string Name, string? Color, string? ImageUrl = null);
public sealed record QueryResult(IReadOnlyList<string> Columns, IReadOnlyList<string[]> Rows, bool Truncated,
    long ElapsedMs, string? Error);
public sealed record SampleQuery(string Title, string Sql);
public sealed record CaseEditPage(int? Id, CaseForm Form, IReadOnlyList<Skin> Skins, long Openings);
public sealed record UserEditPage(UserRow User, UserEditForm Form);
public sealed record ReportDefinition(string Key, string Title, string Description, string Function, bool HasCount);
public sealed record ReportPage(ReportForm Form, IReadOnlyList<ReportDefinition> Reports, ReportDefinition? Selected,
    QueryResult? Result, string? Sql);

// ---------------------------------------------------------------------
// View ve katalog sorgularının sonuçları (SqlQuery ile okunur)
// ---------------------------------------------------------------------
public sealed class CaseAdminRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public string Color { get; set; } = "";
    public bool IsActive { get; set; }
    public long SkinCount { get; set; }
    public long OpeningCount { get; set; }
}

public sealed class UserRow
{
    public string Id { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string? Email { get; set; }
    public string RoleNames { get; set; } = "";
    public decimal Balance { get; set; }
    public long ItemCount { get; set; }
    public bool IsActive { get; set; }
    public bool HasHistory { get; set; }
}

public sealed class MarketSummary
{
    public long UserCount { get; set; }
    public long ItemCount { get; set; }
    public long ActiveListingCount { get; set; }
    public long SaleCount { get; set; }
    public decimal SalesVolume { get; set; }
    public decimal CommissionTotal { get; set; }
    public long CaseOpeningCount { get; set; }
    public decimal CaseRevenue { get; set; }
    public long PendingTradeCount { get; set; }
    public decimal TotalBalance { get; set; }
}

public sealed class SkinStats
{
    public long ItemsInCirculation { get; set; }
    public long ActiveListings { get; set; }
    public decimal? LowestPrice { get; set; }
    public long SalesCount { get; set; }
    public decimal? AvgSalePrice { get; set; }
    public DateTime? LastSaleAt { get; set; }
}

public sealed class CaseOdds
{
    public int CaseId { get; set; }
    public string CaseName { get; set; } = "";
    public int SkinId { get; set; }
    public string SkinName { get; set; } = "";
    public string ImageKey { get; set; } = "";
    public string? ImageUrl { get; set; }
    public string RarityName { get; set; } = "";
    public string RarityColor { get; set; } = "";
    public short RarityOrder { get; set; }
    public int Weight { get; set; }
    public decimal ChancePercent { get; set; }
}

public sealed class RecentDrop
{
    public long Id { get; set; }
    public string UserName { get; set; } = "";
    public string CaseName { get; set; } = "";
    public string SkinName { get; set; } = "";
    public string ImageKey { get; set; } = "";
    public string? ImageUrl { get; set; }
    public string RarityColor { get; set; } = "";
    public decimal Wear { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class UserCollection
{
    public string DisplayName { get; set; } = "";
    public long ItemCount { get; set; }
    public decimal EstimatedValue { get; set; }
    public decimal Balance { get; set; }
}

public sealed class CategorySummary
{
    public string CategoryName { get; set; } = "";
    public long SkinCount { get; set; }
    public long ItemCount { get; set; }
    public long ActiveListingCount { get; set; }
}

public sealed class RewardStatus
{
    public bool ClaimedToday { get; set; }
    public int Streak { get; set; }
}

public sealed class TableInfo
{
    public string Name { get; set; } = "";
    public long Rows { get; set; }
    public int Columns { get; set; }
    public long Bytes { get; set; }
    public string? Description { get; set; }
}

public sealed class ColumnInfo
{
    public string Table { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public bool NotNull { get; set; }
    public string? DefaultValue { get; set; }
    public string? Description { get; set; }
}

public sealed class ConstraintInfo
{
    public string Table { get; set; } = "";
    public string Name { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Definition { get; set; } = "";
}

public sealed class IndexInfo
{
    public string Table { get; set; } = "";
    public string Name { get; set; } = "";
    public string Definition { get; set; } = "";
}

public sealed class ViewInfo
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string Definition { get; set; } = "";
}

public sealed class RoutineInfo
{
    public string Name { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Arguments { get; set; } = "";
    public string? Description { get; set; }
    public string Definition { get; set; } = "";
}

public sealed class TriggerInfo
{
    public string Name { get; set; } = "";
    public string Table { get; set; } = "";
    public string Function { get; set; } = "";
    public string Definition { get; set; } = "";
}

public sealed class AuditRow
{
    public long Id { get; set; }
    public string TableName { get; set; } = "";
    public string Operation { get; set; } = "";
    public string? RowKey { get; set; }
    public string? Actor { get; set; }
    public string? OldData { get; set; }
    public string? NewData { get; set; }
    public DateTime ChangedAt { get; set; }
}

public sealed record AuditChange(string Field, string? Before, string? After);

public static class Ui
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static IReadOnlyDictionary<string, string> Images { get; } = new Dictionary<string, string>
    {
        ["violet"] = "Mor enerji tüfeği",
        ["blade"] = "Mor ve yeşil bıçak",
        ["tide"] = "Turkuaz enerji tabancası",
        ["ember"] = "Kızıl enerji tüfeği",
        ["gauntlet"] = "Zümrüt eldivenler",
        ["pulse"] = "Pembe enerji tabancası"
    };

    // Uygulama açılırken asinma_durumlari tablosundan yüklenir.
    public static IReadOnlyList<WearCondition> Conditions { get; set; } = [];

    public static WearCondition? Condition(decimal wear) => Conditions.FirstOrDefault(c =>
        wear >= c.MinWear && (wear < c.MaxWear || (c.MaxWear == 1m && wear == 1m)));

    public static ArtModel Art(Skin skin) => new(skin.ImageKey, skin.Name, skin.Rarity?.Color, skin.ImageUrl);
    public static ArtModel Art(CaseOdds odds) => new(odds.ImageKey, odds.SkinName, odds.RarityColor, odds.ImageUrl);
    public static ArtModel Art(RecentDrop drop) => new(drop.ImageKey, drop.SkinName, drop.RarityColor, drop.ImageUrl);

    public static string Money(decimal amount) => amount.ToString("N2", Turkish);
    public static string Number(long value) => value.ToString("N0", Turkish);
    public static string Percent(decimal value) => "%" + value.ToString("0.##", Turkish);
    public static string Wear(decimal value) => value.ToString("0.000000", Turkish);
    public static string WearPercent(decimal value) => (value * 100).ToString("0.######", CultureInfo.InvariantCulture) + "%";
    public static string Css(decimal value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    public static string Date(DateTime value) =>
        TimeZoneInfo.ConvertTimeBySystemTimeZoneId(value, "Europe/Istanbul").ToString("dd.MM.yyyy HH:mm", Turkish);
    public static string ShortDate(DateTime value) =>
        TimeZoneInfo.ConvertTimeBySystemTimeZoneId(value, "Europe/Istanbul").ToString("dd.MM", Turkish);

    public static string Bytes(long bytes) => bytes switch
    {
        >= 1024 * 1024 => (bytes / 1024m / 1024m).ToString("0.0", Turkish) + " MB",
        >= 1024 => (bytes / 1024m).ToString("0", Turkish) + " kB",
        _ => bytes + " B"
    };

    public static string TradeStatus(string status) => status switch
    {
        TradeOffer.Accepted => "Kabul edildi",
        TradeOffer.Rejected => "Reddedildi",
        TradeOffer.Cancelled => "İptal edildi",
        TradeOffer.Expired => "Geçersiz kaldı",
        _ => "Bekliyor"
    };

    public static string MovementReason(string reason) => reason switch
    {
        "deposit" => "Başlangıç yüklemesi",
        "purchase" => "Satın alma",
        "sale" => "Satış geliri",
        "case_open" => "Kasa açma",
        "daily_reward" => "Günlük ödül",
        _ => "Diğer"
    };

    public static string MovementIcon(string reason) => reason switch
    {
        "deposit" => "＋",
        "purchase" => "🛒",
        "sale" => "💸",
        "case_open" => "🎁",
        "daily_reward" => "⭐",
        _ => "•"
    };

    public static string ConstraintKind(string kind) => kind switch
    {
        "p" => "PRIMARY KEY",
        "f" => "FOREIGN KEY",
        "u" => "UNIQUE",
        "c" => "CHECK",
        "x" => "EXCLUDE",
        _ => kind
    };

    public static string Operation(string operation) => operation switch
    {
        "INSERT" => "Ekleme",
        "UPDATE" => "Güncelleme",
        "DELETE" => "Silme",
        _ => operation
    };

    // Denetim kaydında yalnızca değişen alanları göster.
    public static IReadOnlyList<AuditChange> AuditChanges(AuditRow row)
    {
        var before = Parse(row.OldData);
        var after = Parse(row.NewData);
        var keys = before.Keys.Union(after.Keys);
        return keys
            .Select(key => new AuditChange(key, before.GetValueOrDefault(key), after.GetValueOrDefault(key)))
            .Where(change => row.Operation != "UPDATE" || change.Before != change.After)
            .ToList();

        static Dictionary<string, string?> Parse(string? json)
        {
            if (string.IsNullOrEmpty(json))
                return new Dictionary<string, string?>();
            using var document = JsonDocument.Parse(json);
            return document.RootElement.EnumerateObject().ToDictionary(
                property => property.Name,
                property => property.Value.ValueKind == JsonValueKind.Null ? null : property.Value.ToString());
        }
    }
}
