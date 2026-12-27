using Microsoft.EntityFrameworkCore;
using SkinPazar.Web.Data;
using SkinPazar.Web.Models;

namespace SkinPazar.Web.Services;

public sealed class CaseService(MarketDbContext db)
{
    private const int ReelLength = 46;
    private const int WinnerIndex = 39;

    public async Task<CasesPage> ListAsync()
    {
        var cases = await db.Cases.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.Price).ToListAsync();
        var odds = await OddsAsync(db);
        var openings = await db.CaseOpenings.GroupBy(o => o.CaseId)
            .Select(g => new { CaseId = g.Key, Count = g.LongCount() })
            .ToDictionaryAsync(g => g.CaseId, g => g.Count);

        var cards = cases.Select(c => new CaseCard(c, odds.Where(o => o.CaseId == c.Id).ToList(),
            openings.GetValueOrDefault(c.Id))).ToList();
        return new(cards, await RecentAsync(0));
    }

    public async Task<CaseDetailPage?> DetailAsync(int caseId)
    {
        var item = await db.Cases.AsNoTracking().SingleOrDefaultAsync(c => c.Id == caseId && c.IsActive);
        return item is null ? null : new(item, await OddsAsync(db, caseId: caseId), await RecentAsync(caseId));
    }

    public Task<(long Value, string? Error)> OpenAsync(string userId, int caseId) =>
        MarketService.ScalarAsync<long>(db, $"SELECT skin_pazar.kasa_ac({caseId}, {userId}) AS \"Value\"");

    public async Task<CaseResultPage?> ResultAsync(long openingId, string userId)
    {
        var opening = await db.CaseOpenings.AsNoTracking()
            .Include(o => o.Case)
            .Include(o => o.Item).ThenInclude(i => i.Skin).ThenInclude(s => s.Rarity)
            .Include(o => o.Item).ThenInclude(i => i.Skin).ThenInclude(s => s.Category)
            .SingleOrDefaultAsync(o => o.Id == openingId && o.UserId == userId);
        if (opening is null)
            return null;

        // Makara yalnızca görseldir; kazanılan eşyayı veritabanı kasa_ac ile önceden seçti.
        var odds = await OddsAsync(db, caseId: opening.CaseId);
        var skin = opening.Item.Skin;
        var winner = odds.FirstOrDefault(o => o.SkinId == skin.Id) ?? new CaseOdds
        {
            SkinId = skin.Id, SkinName = skin.Name, ImageKey = skin.ImageKey, ImageUrl = skin.ImageUrl,
            RarityName = skin.Rarity.Name, RarityColor = skin.Rarity.Color
        };
        IReadOnlyList<CaseOdds> pool = odds.Count > 0 ? odds : new[] { winner };
        var total = pool.Sum(o => o.Weight);
        var random = new Random(unchecked((int)openingId * 7919));
        var reel = Enumerable.Range(0, ReelLength).Select(index =>
        {
            if (index == WinnerIndex)
                return winner;
            var roll = random.Next(Math.Max(total, 1));
            foreach (var entry in pool)
            {
                roll -= entry.Weight;
                if (roll < 0)
                    return entry;
            }
            return pool[^1];
        }).ToList();

        return new(opening, reel, WinnerIndex);
    }

    internal static async Task<IReadOnlyList<CaseOdds>> OddsAsync(MarketDbContext db, int caseId = 0, int skinId = 0) =>
        await db.Database.SqlQuery<CaseOdds>($"""
            SELECT case_id AS "CaseId", case_name AS "CaseName", skin_id AS "SkinId", skin_name AS "SkinName",
                   odds.image_key AS "ImageKey", s.image_url AS "ImageUrl", rarity_name AS "RarityName", rarity_color AS "RarityColor",
                   rarity_order AS "RarityOrder", weight AS "Weight", chance_percent AS "ChancePercent"
            FROM skin_pazar.v_kasa_olasiliklari AS odds
            JOIN skin_pazar.skinler AS s ON s.id = odds.skin_id
            WHERE ({caseId} = 0 OR case_id = {caseId}) AND ({skinId} = 0 OR skin_id = {skinId})
            ORDER BY case_id, rarity_order DESC, chance_percent, skin_name
            """).ToListAsync();

    private async Task<IReadOnlyList<RecentDrop>> RecentAsync(int caseId) =>
        await db.Database.SqlQuery<RecentDrop>($"""
            SELECT o.id AS "Id", u."DisplayName" AS "UserName", c.name AS "CaseName", s.name AS "SkinName",
                   s.image_key AS "ImageKey", s.image_url AS "ImageUrl", r.color AS "RarityColor", i.wear AS "Wear", o.created_at AS "CreatedAt"
            FROM skin_pazar.kasa_acilislari AS o
            JOIN skin_pazar.kullanicilar AS u ON u."Id" = o.user_id
            JOIN skin_pazar.kasalar AS c ON c.id = o.case_id
            JOIN skin_pazar.envanter_esyalari AS i ON i.id = o.item_id
            JOIN skin_pazar.skinler AS s ON s.id = i.skin_id
            JOIN skin_pazar.nadirlikler AS r ON r.id = s.rarity_id
            WHERE ({caseId} = 0 OR o.case_id = {caseId})
            ORDER BY o.id DESC
            LIMIT 12
            """).ToListAsync();
}
