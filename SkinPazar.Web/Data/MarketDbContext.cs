using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SkinPazar.Web.Models;

namespace SkinPazar.Web.Data;

public sealed class MarketDbContext(DbContextOptions<MarketDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Rarity> Rarities => Set<Rarity>();
    public DbSet<WearCondition> WearConditions => Set<WearCondition>();
    public DbSet<Skin> Skins => Set<Skin>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<BalanceMovement> BalanceMovements => Set<BalanceMovement>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<TradeOffer> TradeOffers => Set<TradeOffer>();
    public DbSet<GameCase> Cases => Set<GameCase>();
    public DbSet<CaseContent> CaseContents => Set<CaseContent>();
    public DbSet<CaseOpening> CaseOpenings => Set<CaseOpening>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<TopUpPackage> TopUpPackages => Set<TopUpPackage>();
    public DbSet<DemoCard> DemoCards => Set<DemoCard>();
    public DbSet<WalletTopUp> WalletTopUps => Set<WalletTopUp>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("skin_pazar");
        builder.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(50).IsRequired();

        // ASP.NET Identity tabloları da Türkçe adlarıyla eşlenir (sütun adları Identity'nin kendisidir).
        builder.Entity<AppUser>().ToTable("kullanicilar");
        builder.Entity<IdentityRole>().ToTable("roller");
        builder.Entity<IdentityUserRole<string>>().ToTable("kullanici_rolleri");
        builder.Entity<IdentityUserClaim<string>>().ToTable("kullanici_talepleri");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("rol_talepleri");
        builder.Entity<IdentityUserLogin<string>>().ToTable("kullanici_girisleri");
        builder.Entity<IdentityUserToken<string>>().ToTable("kullanici_belirtecleri");

        Map<Category>(builder, "kategoriler");
        Map<Rarity>(builder, "nadirlikler");
        Map<WearCondition>(builder, "asinma_durumlari");
        Map<Skin>(builder, "skinler");
        Map<InventoryItem>(builder, "envanter_esyalari");
        Map<Listing>(builder, "ilanlar");
        Map<Wallet>(builder, "cuzdanlar");
        Map<BalanceMovement>(builder, "bakiye_hareketleri");
        Map<Sale>(builder, "satislar");
        Map<TradeOffer>(builder, "takas_teklifleri");
        Map<GameCase>(builder, "kasalar");
        Map<CaseContent>(builder, "kasa_icerikleri");
        Map<CaseOpening>(builder, "kasa_acilislari");
        Map<Favorite>(builder, "favoriler");
        Map<TopUpPackage>(builder, "top_up_packages");
        Map<DemoCard>(builder, "demo_cards");
        Map<WalletTopUp>(builder, "wallet_top_ups");
        builder.Entity<TopUpPackage>().HasKey(package => package.Amount);
        builder.Entity<DemoCard>().HasKey(card => card.Code);
        builder.Entity<WalletTopUp>().HasKey(topUp => topUp.RequestId);
        builder.Entity<WalletTopUp>().HasOne(topUp => topUp.Card).WithMany().HasForeignKey(topUp => topUp.CardCode);

        builder.Entity<Wallet>().HasKey(w => w.UserId);
        builder.Entity<WearCondition>().HasKey(c => c.Code);
        builder.Entity<CaseContent>().HasKey(c => new { c.CaseId, c.SkinId });
        builder.Entity<Favorite>().HasKey(f => new { f.UserId, f.SkinId });

        builder.Entity<Wallet>().Property(w => w.Balance).HasPrecision(16, 2);
        builder.Entity<BalanceMovement>().Property(m => m.Delta).HasPrecision(16, 2);
        builder.Entity<BalanceMovement>().Property(m => m.BalanceAfter).HasPrecision(16, 2);
        builder.Entity<InventoryItem>().Property(i => i.Wear).HasPrecision(7, 6);
        builder.Entity<WearCondition>().Property(c => c.MinWear).HasPrecision(7, 6);
        builder.Entity<WearCondition>().Property(c => c.MaxWear).HasPrecision(7, 6);
        builder.Entity<Listing>().Property(l => l.Price).HasPrecision(12, 2);
        builder.Entity<Sale>().Property(s => s.Commission).HasPrecision(12, 2);
        builder.Entity<GameCase>().Property(c => c.Price).HasPrecision(12, 2);
        builder.Entity<CaseOpening>().Property(o => o.PricePaid).HasPrecision(12, 2);

        builder.Entity<Skin>().HasOne(s => s.Rarity).WithMany().HasForeignKey(s => s.RarityId);
        builder.Entity<Listing>().HasOne(l => l.Item).WithMany(i => i.Listings).HasForeignKey(l => l.ItemId);
        builder.Entity<TradeOffer>().HasOne(o => o.Sender).WithMany().HasForeignKey(o => o.SenderId);
        builder.Entity<TradeOffer>().HasOne(o => o.Recipient).WithMany().HasForeignKey(o => o.RecipientId);
        builder.Entity<TradeOffer>().HasOne(o => o.OfferedItem).WithMany().HasForeignKey(o => o.OfferedItemId);
        builder.Entity<TradeOffer>().HasOne(o => o.RequestedItem).WithMany().HasForeignKey(o => o.RequestedItemId);
        builder.Entity<CaseContent>().HasOne(c => c.Case).WithMany(c => c.Contents).HasForeignKey(c => c.CaseId);
        builder.Entity<CaseContent>().HasOne(c => c.Skin).WithMany().HasForeignKey(c => c.SkinId);
        builder.Entity<CaseOpening>().HasOne(o => o.Case).WithMany().HasForeignKey(o => o.CaseId);
        builder.Entity<CaseOpening>().HasOne(o => o.User).WithMany().HasForeignKey(o => o.UserId);
        builder.Entity<CaseOpening>().HasOne(o => o.Item).WithMany().HasForeignKey(o => o.ItemId);
        builder.Entity<Favorite>().HasOne<AppUser>().WithMany().HasForeignKey(f => f.UserId);
        builder.Entity<Favorite>().HasOne<Skin>().WithMany().HasForeignKey(f => f.SkinId);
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
