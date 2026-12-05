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

public sealed class Skin
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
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
