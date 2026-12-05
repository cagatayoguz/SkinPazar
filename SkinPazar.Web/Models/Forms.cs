using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace SkinPazar.Web.Models;

public sealed class MarketFilter
{
    [StringLength(80, ErrorMessage = "Arama metni en fazla 80 karakter olabilir.")]
    public string? Query { get; set; }
    public int? CategoryId { get; set; }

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
    [Required(ErrorMessage = "Bir demo görseli seçin.")]
    public string ImageKey { get; set; } = "";
}

public sealed record MarketPage(MarketFilter Filter, IReadOnlyList<Listing> Listings, IReadOnlyList<Category> Categories);
public sealed record InventoryRow(InventoryItem Item, Listing? Listing);
public sealed record TradePartner(string Id, string Name);
public sealed record TradesPage(IReadOnlyList<TradeOffer> Offers, string UserId, TradeForm Form,
    IReadOnlyList<TradePartner> Partners, IReadOnlyList<InventoryItem> OwnItems, IReadOnlyList<InventoryItem> PartnerItems);
public sealed record HistoryPage(IReadOnlyList<Sale> Sales, IReadOnlyList<BalanceMovement> Movements, string UserId);
public sealed record CatalogPage(IReadOnlyList<Category> Categories, IReadOnlyList<Skin> Skins);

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

    public static string Money(decimal amount) => amount.ToString("N2", Turkish);
    public static string Wear(decimal value) => value.ToString("0.000000", Turkish);
    public static string WearPercent(decimal value) => (value * 100).ToString("0.######", CultureInfo.InvariantCulture) + "%";
    public static string Date(DateTime value) =>
        TimeZoneInfo.ConvertTimeBySystemTimeZoneId(value, "Europe/Istanbul").ToString("dd.MM.yyyy HH:mm", Turkish);

    public static string TradeStatus(string status) => status switch
    {
        TradeOffer.Accepted => "Kabul edildi",
        TradeOffer.Rejected => "Reddedildi",
        _ => "Bekliyor"
    };
}
