using Microsoft.EntityFrameworkCore;
using SkinPazar.Web.Data;
using SkinPazar.Web.Models;

namespace SkinPazar.Web.Services;

public sealed class TradeService(MarketDbContext db)
{
    public async Task<TradesPage> BrowseAsync(string userId, TradeForm form)
    {
        var partners = await db.Users.AsNoTracking()
            .Where(u => u.Id != userId && db.InventoryItems.Any(i => i.OwnerId == u.Id
                && !i.Listings.Any(l => l.Status == Listing.Active)))
            .OrderBy(u => u.DisplayName).ThenBy(u => u.Id)
            .Select(u => new TradePartner(u.Id, u.DisplayName)).ToListAsync();

        var ownItems = await AvailableAsync(userId);
        var partnerItems = partners.Any(p => p.Id == form.RecipientId)
            ? await AvailableAsync(form.RecipientId!) : [];
        var offers = await db.TradeOffers.AsNoTracking()
            .Where(o => o.SenderId == userId || o.RecipientId == userId)
            .Include(o => o.Sender).Include(o => o.Recipient)
            .Include(o => o.OfferedItem).ThenInclude(i => i.Skin).ThenInclude(s => s.Rarity)
            .Include(o => o.RequestedItem).ThenInclude(i => i.Skin).ThenInclude(s => s.Rarity)
            .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id).ToListAsync();

        return new(offers, userId, form, partners, ownItems, partnerItems);
    }

    public Task<string?> SendAsync(string senderId, TradeForm form) =>
        MarketService.ExecuteAsync(db,
            $"CALL skin_pazar.takas_gonder({form.OfferedItemId}, {form.RequestedItemId}, {senderId}, {form.RecipientId})");

    public Task<string?> AcceptAsync(string recipientId, int tradeId) =>
        MarketService.ExecuteAsync(db, $"CALL skin_pazar.takas_kabul_et({tradeId}, {recipientId})");

    public Task<string?> RejectAsync(string recipientId, int tradeId) =>
        MarketService.ExecuteAsync(db, $"CALL skin_pazar.takas_reddet({tradeId}, {recipientId})");

    public Task<string?> CancelAsync(string senderId, int tradeId) =>
        MarketService.ExecuteAsync(db, $"CALL skin_pazar.takas_iptal_et({tradeId}, {senderId})");

    private Task<List<InventoryItem>> AvailableAsync(string userId) =>
        db.InventoryItems.AsNoTracking().Include(i => i.Skin).ThenInclude(s => s.Rarity)
            .Where(i => i.OwnerId == userId && !i.Listings.Any(l => l.Status == Listing.Active))
            .OrderBy(i => i.Skin.Name).ThenBy(i => i.Id).ToListAsync();
}
