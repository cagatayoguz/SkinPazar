using Microsoft.EntityFrameworkCore;
using SkinPazar.Web.Data;
using SkinPazar.Web.Models;

namespace SkinPazar.Web.Services;

public sealed class WalletService(MarketDbContext db, AccountService account, IWebHostEnvironment environment,
    IConfiguration configuration)
{
    public bool TopUpEnabled => environment.IsDevelopment() && configuration.GetValue("Demo:Enabled", true);

    public async Task<WalletPage> GetPageAsync(string userId, TopUpForm? form = null)
    {
        var balance = await account.GetBalanceAsync(userId);
        var recent = await db.WalletTopUps.AsNoTracking().Where(topUp => topUp.UserId == userId)
            .Include(topUp => topUp.Card).OrderByDescending(topUp => topUp.CreatedAt)
            .ThenByDescending(topUp => topUp.RequestId).Take(5).ToListAsync();

        var packages = TopUpEnabled
            ? await db.TopUpPackages.AsNoTracking().OrderBy(package => package.Amount).ToListAsync()
            : [];
        var cards = TopUpEnabled
            ? await db.DemoCards.AsNoTracking().OrderByDescending(card => card.Code).ToListAsync()
            : [];
        form ??= new TopUpForm
        {
            RequestId = Guid.NewGuid(),
            Amount = packages.FirstOrDefault()?.Amount ?? 0,
            CardCode = cards.FirstOrDefault()?.Code ?? ""
        };

        return new(balance, form, TopUpEnabled, packages, cards, recent);
    }

    public Task<string?> TopUpAsync(string userId, TopUpForm form) =>
        MarketService.ExecuteAsync(db,
            $"CALL skin_pazar.top_up_wallet({form.RequestId}, {userId}, {form.Amount}, {form.CardCode})");
}
