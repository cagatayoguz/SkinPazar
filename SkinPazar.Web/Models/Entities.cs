using Microsoft.AspNetCore.Identity;

namespace SkinPazar.Web.Models;

public sealed class AppUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
}

public static class Roles
{
    public const string Member = "Standart Kullanıcı";
    public const string Admin = "Yönetici";
}

public sealed class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public sealed class Rarity
{
    public short Id { get; set; }
    public string Name { get; set; } = "";
    public string Color { get; set; } = "";
    public short SortOrder { get; set; }
}

public sealed class WearCondition
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal MinWear { get; set; }
    public decimal MaxWear { get; set; }
}

public sealed class Skin
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public string? ExternalId { get; set; }
    public string? ImageUrl { get; set; }
    public string? WeaponType { get; set; }
    public short RarityId { get; set; }
    public Rarity Rarity { get; set; } = null!;
    public string Name { get; set; } = "";
    public string ImageKey { get; set; } = "";
}

public sealed class InventoryItem
{
    public int Id { get; set; }
    public int SkinId { get; set; }
    public Skin Skin { get; set; } = null!;
    public string OwnerId { get; set; } = "";
    public decimal Wear { get; set; }
    public List<Listing> Listings { get; set; } = [];
}

public sealed class Listing
{
    public const string Active = "active";

    public int Id { get; set; }
    public int ItemId { get; set; }
    public InventoryItem Item { get; set; } = null!;
    public string SellerId { get; set; } = "";
    public decimal Price { get; set; }
    public string Status { get; set; } = Active;
    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
}

public sealed class Wallet
{
    public string UserId { get; set; } = "";
    public decimal Balance { get; set; }
}

public sealed class BalanceMovement
{
    public long Id { get; set; }
    public string UserId { get; set; } = "";
    public decimal Delta { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Reason { get; set; } = "other";
    public long? SaleId { get; set; }
    public long? CaseOpeningId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class Sale
{
    public long Id { get; set; }
    public int ListingId { get; set; }
    public Listing Listing { get; set; } = null!;
    public string BuyerId { get; set; } = "";
    public decimal Commission { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class TradeOffer
{
    public const string Pending = "pending";
    public const string Accepted = "accepted";
    public const string Rejected = "rejected";
    public const string Cancelled = "cancelled";
    public const string Expired = "expired";

    public int Id { get; set; }
    public string SenderId { get; set; } = "";
    public AppUser Sender { get; set; } = null!;
    public string RecipientId { get; set; } = "";
    public AppUser Recipient { get; set; } = null!;
    public int OfferedItemId { get; set; }
    public InventoryItem OfferedItem { get; set; } = null!;
    public int RequestedItemId { get; set; }
    public InventoryItem RequestedItem { get; set; } = null!;
    public string Status { get; set; } = Pending;
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}

public sealed class GameCase
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Price { get; set; }
    public string Color { get; set; } = "#cab4ff";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public List<CaseContent> Contents { get; set; } = [];
}

public sealed class CaseContent
{
    public int CaseId { get; set; }
    public GameCase Case { get; set; } = null!;
    public int SkinId { get; set; }
    public Skin Skin { get; set; } = null!;
    public int Weight { get; set; }
}

public sealed class CaseOpening
{
    public long Id { get; set; }
    public int CaseId { get; set; }
    public GameCase Case { get; set; } = null!;
    public string UserId { get; set; } = "";
    public AppUser User { get; set; } = null!;
    public int ItemId { get; set; }
    public InventoryItem Item { get; set; } = null!;
    public decimal PricePaid { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class Favorite
{
    public string UserId { get; set; } = "";
    public int SkinId { get; set; }
    public DateTime CreatedAt { get; set; }
}
