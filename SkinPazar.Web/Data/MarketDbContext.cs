using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SkinPazar.Web.Models;

namespace SkinPazar.Web.Data;

public sealed class MarketDbContext(DbContextOptions<MarketDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Skin> Skins => Set<Skin>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<BalanceMovement> BalanceMovements => Set<BalanceMovement>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<TradeOffer> TradeOffers => Set<TradeOffer>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("skin_pazar");
        builder.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(50).IsRequired();

        Map<Category>(builder, "categories");
        Map<Skin>(builder, "skins");
        Map<InventoryItem>(builder, "inventory_items");
        Map<Listing>(builder, "listings");
        Map<Wallet>(builder, "wallets");
        Map<BalanceMovement>(builder, "balance_movements");
        Map<Sale>(builder, "sales");
        Map<TradeOffer>(builder, "trade_offers");

        builder.Entity<Wallet>().HasKey(w => w.UserId);
        builder.Entity<Wallet>().Property(w => w.Balance).HasPrecision(16, 2);
        builder.Entity<BalanceMovement>().Property(m => m.Delta).HasPrecision(16, 2);
        builder.Entity<BalanceMovement>().Property(m => m.BalanceAfter).HasPrecision(16, 2);
        builder.Entity<InventoryItem>().Property(i => i.Wear).HasPrecision(7, 6);
        builder.Entity<Listing>().Property(l => l.Price).HasPrecision(12, 2);
        builder.Entity<Sale>().Property(s => s.Commission).HasPrecision(12, 2);
        builder.Entity<Listing>().HasOne(l => l.Item).WithMany(i => i.Listings).HasForeignKey(l => l.ItemId);
        builder.Entity<TradeOffer>().HasOne(o => o.Sender).WithMany().HasForeignKey(o => o.SenderId);
        builder.Entity<TradeOffer>().HasOne(o => o.Recipient).WithMany().HasForeignKey(o => o.RecipientId);
        builder.Entity<TradeOffer>().HasOne(o => o.OfferedItem).WithMany().HasForeignKey(o => o.OfferedItemId);
        builder.Entity<TradeOffer>().HasOne(o => o.RequestedItem).WithMany().HasForeignKey(o => o.RequestedItemId);
    }

    private static void Map<TEntity>(ModelBuilder builder, string table) where TEntity : class
    {
        var entity = builder.Entity<TEntity>().ToTable(table);
        foreach (var property in entity.Metadata.GetProperties())
        {
            var column = Regex.Replace(property.Name, "(?<!^)[A-Z]", "_$0").ToLowerInvariant();
            property.SetColumnName(column);
        }
    }
}
