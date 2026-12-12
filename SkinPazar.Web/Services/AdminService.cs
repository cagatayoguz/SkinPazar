using System.Diagnostics;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SkinPazar.Web.Data;
using SkinPazar.Web.Models;

namespace SkinPazar.Web.Services;

public sealed class AdminService(MarketDbContext db, NpgsqlDataSource dataSource, CatalogService catalog)
{
    private const int MaxRows = 200;
    private static readonly string[] ReadOnlyStarts = ["select", "with", "table", "values", "explain", "show"];

    public async Task<AdminDashboard> DashboardAsync()
    {
        var settings = (await db.Database.SqlQuery<SettingsForm>($"""
            SELECT round(commission_rate * 100, 2) AS "CommissionPercent",
                   daily_reward AS "DailyReward", streak_bonus AS "StreakBonus"
            FROM skin_pazar.pazar_ayarlari WHERE id = 1
            """).ToListAsync()).Single();

        var collectors = await db.Database.SqlQuery<UserCollection>($"""
            SELECT display_name AS "DisplayName", item_count AS "ItemCount",
                   estimated_value AS "EstimatedValue", balance AS "Balance"
            FROM skin_pazar.v_kullanici_koleksiyonlari
            ORDER BY estimated_value DESC, item_count DESC, display_name
            LIMIT 5
            """).ToListAsync();

        var categories = await db.Database.SqlQuery<CategorySummary>($"""
            SELECT category_name AS "CategoryName", skin_count AS "SkinCount",
                   item_count AS "ItemCount", active_listing_count AS "ActiveListingCount"
            FROM skin_pazar.v_kategori_ozeti
            ORDER BY item_count DESC, category_name
            """).ToListAsync();

        return new(await catalog.BrowseAsync(), await MarketService.SummaryAsync(db), settings, collectors, categories);
    }

    public Task<string?> UpdateSettingsAsync(string actorId, SettingsForm form) =>
        MarketService.ExecuteAsync(db, $"""
            CALL skin_pazar.pazar_ayarlarini_guncelle({actorId}, {Math.Round(form.CommissionPercent / 100m, 4)},
                                                   {form.DailyReward}, {form.StreakBonus})
            """);

    public async Task<SchemaPage> SchemaAsync()
    {
        var tables = await db.Database.SqlQuery<TableInfo>($"""
            SELECT table_name AS "Name", row_count AS "Rows", column_count AS "Columns",
                   total_bytes AS "Bytes", description AS "Description"
            FROM skin_pazar.tablo_ozeti()
            """).ToListAsync();

        var columns = await db.Database.SqlQuery<ColumnInfo>($"""
            SELECT cl.relname::text AS "Table", a.attname::text AS "Name",
                   format_type(a.atttypid, a.atttypmod) AS "Type", a.attnotnull AS "NotNull",
                   pg_get_expr(d.adbin, d.adrelid) AS "DefaultValue",
                   col_description(cl.oid, a.attnum) AS "Description"
            FROM pg_attribute AS a
            JOIN pg_class AS cl ON cl.oid = a.attrelid
            JOIN pg_namespace AS n ON n.oid = cl.relnamespace
            LEFT JOIN pg_attrdef AS d ON d.adrelid = a.attrelid AND d.adnum = a.attnum
            WHERE n.nspname = 'skin_pazar' AND cl.relkind = 'r' AND a.attnum > 0 AND NOT a.attisdropped
            ORDER BY cl.relname, a.attnum
            """).ToListAsync();

        var constraints = await db.Database.SqlQuery<ConstraintInfo>($"""
            SELECT cl.relname::text AS "Table", co.conname::text AS "Name",
                   co.contype::text AS "Kind", pg_get_constraintdef(co.oid, true) AS "Definition"
            FROM pg_constraint AS co
            JOIN pg_class AS cl ON cl.oid = co.conrelid
            JOIN pg_namespace AS n ON n.oid = cl.relnamespace
            WHERE n.nspname = 'skin_pazar'
            ORDER BY cl.relname, co.contype, co.conname
            """).ToListAsync();

        var indexes = await db.Database.SqlQuery<IndexInfo>($"""
            SELECT tablename::text AS "Table", indexname::text AS "Name", indexdef AS "Definition"
            FROM pg_indexes WHERE schemaname = 'skin_pazar'
            ORDER BY tablename, indexname
            """).ToListAsync();

        var views = await db.Database.SqlQuery<ViewInfo>($"""
            SELECT c.relname::text AS "Name", obj_description(c.oid, 'pg_class') AS "Description",
                   pg_get_viewdef(c.oid, true) AS "Definition"
            FROM pg_class AS c JOIN pg_namespace AS n ON n.oid = c.relnamespace
            WHERE n.nspname = 'skin_pazar' AND c.relkind = 'v'
            ORDER BY c.relname
            """).ToListAsync();

        var routines = await db.Database.SqlQuery<RoutineInfo>($"""
            SELECT p.proname::text AS "Name",
                   CASE p.prokind WHEN 'p' THEN 'Procedure' ELSE 'Fonksiyon' END AS "Kind",
                   pg_get_function_identity_arguments(p.oid) AS "Arguments",
                   obj_description(p.oid, 'pg_proc') AS "Description",
                   pg_get_functiondef(p.oid) AS "Definition"
            FROM pg_proc AS p JOIN pg_namespace AS n ON n.oid = p.pronamespace
            WHERE n.nspname = 'skin_pazar' AND p.prokind IN ('f', 'p')
            ORDER BY p.prokind DESC, p.proname
            """).ToListAsync();

        var triggers = await db.Database.SqlQuery<TriggerInfo>($"""
            SELECT t.tgname::text AS "Name", c.relname::text AS "Table", p.proname::text AS "Function",
                   pg_get_triggerdef(t.oid, true) AS "Definition"
            FROM pg_trigger AS t
            JOIN pg_class AS c ON c.oid = t.tgrelid
            JOIN pg_namespace AS n ON n.oid = c.relnamespace
            JOIN pg_proc AS p ON p.oid = t.tgfoid
            WHERE n.nspname = 'skin_pazar' AND NOT t.tgisinternal
            ORDER BY c.relname, t.tgname
            """).ToListAsync();

        return new(tables, columns, constraints, indexes, views, routines, triggers);
    }

    public async Task<AuditPage> AuditAsync(string? table)
    {
        var filter = table ?? "";
        var rows = await db.Database.SqlQuery<AuditRow>($"""
            SELECT a.id AS "Id", a.table_name AS "TableName", a.operation AS "Operation", a.row_key AS "RowKey",
                   u."DisplayName" AS "Actor", a.old_data::text AS "OldData", a.new_data::text AS "NewData",
                   a.changed_at AS "ChangedAt"
            FROM skin_pazar.denetim_kaydi AS a
            LEFT JOIN skin_pazar.kullanicilar AS u ON u."Id" = a.actor_id
            WHERE ({filter} = '' OR a.table_name = {filter})
            ORDER BY a.id DESC
            LIMIT 150
            """).ToListAsync();

        var tables = await db.Database.SqlQuery<string>($"""
            SELECT DISTINCT table_name AS "Value" FROM skin_pazar.denetim_kaydi ORDER BY 1
            """).ToListAsync();
        return new(rows, table, tables);
    }

    // Öğretmenlerin canlı sorgu çalıştırabilmesi için salt okunur konsol.
    // Sorgu READ ONLY transaction içinde, 3 saniye sınırıyla çalışır ve her zaman geri alınır.
    public async Task<QueryResult> RunQueryAsync(string sql)
    {
        var text = sql.Trim().TrimEnd(';').Trim();
        if (text.Length == 0)
            return Fail("Bir sorgu yazın.");
        if (text.Contains(';'))
            return Fail("Konsolda tek seferde yalnızca bir sorgu çalıştırılabilir.");
        var firstWord = new string(text.TakeWhile(char.IsLetter).ToArray()).ToLowerInvariant();
        if (!ReadOnlyStarts.Contains(firstWord))
            return Fail("Konsol yalnızca okuma sorgularını çalıştırır: SELECT, WITH, TABLE, VALUES, EXPLAIN veya SHOW.");

        var watch = Stopwatch.StartNew();
        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            await using (var setup = new NpgsqlCommand(
                "SET TRANSACTION READ ONLY; SET LOCAL statement_timeout = '3s'; SET LOCAL search_path = skin_pazar, pg_catalog",
                connection, transaction))
            {
                await setup.ExecuteNonQueryAsync();
            }

            await using var command = new NpgsqlCommand(text, connection, transaction);
            await using var reader = await command.ExecuteReaderAsync();
            var columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToList();
            var rows = new List<string[]>();
            var truncated = false;
            while (await reader.ReadAsync())
            {
                if (rows.Count == MaxRows)
                {
                    truncated = true;
                    break;
                }
                var row = new string[reader.FieldCount];
                for (var i = 0; i < reader.FieldCount; i++)
                    row[i] = Format(reader, i);
                rows.Add(row);
            }
            return new(columns, rows, truncated, watch.ElapsedMilliseconds, null);
        }
        catch (PostgresException exception)
        {
            var message = exception.SqlState switch
            {
                PostgresErrorCodes.ReadOnlySqlTransaction => "Konsol salt okunurdur; veri değiştiren komutlar çalıştırılamaz.",
                PostgresErrorCodes.QueryCanceled => "Sorgu 3 saniyelik süre sınırını aştı.",
                _ => exception.MessageText + (exception.Position > 0 ? $" (konum {exception.Position})" : "")
            };
            return Fail(message, watch.ElapsedMilliseconds);
        }
        finally
        {
            // Konsol hiçbir zaman commit etmez.
            try
            {
                await transaction.RollbackAsync();
            }
            catch (Exception exception) when (exception is NpgsqlException or InvalidOperationException)
            {
                // Bağlantı koptuysa transaction zaten sonlanmıştır.
            }
        }
    }

    internal static string Format(NpgsqlDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal))
            return "NULL";
        try
        {
            return reader.GetValue(ordinal) switch
            {
                DateTime { Kind: DateTimeKind.Utc } value => Ui.Date(value),
                DateTime value => value.ToString(value.TimeOfDay == TimeSpan.Zero ? "dd.MM.yyyy" : "dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
                DateOnly value => value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
                decimal value => value.ToString(CultureInfo.InvariantCulture),
                double value => value.ToString(CultureInfo.InvariantCulture),
                bool value => value ? "true" : "false",
                Array array => "{" + string.Join(", ", array.Cast<object?>()) + "}",
                var value => Convert.ToString(value, CultureInfo.InvariantCulture) ?? ""
            };
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return "(" + reader.GetDataTypeName(ordinal) + ")";
        }
    }

    private static QueryResult Fail(string message, long elapsed = 0) => new([], [], false, elapsed, message);

    public static IReadOnlyList<SampleQuery> SampleQueries { get; } =
    [
        new("Pazar özeti (view)", "SELECT * FROM v_pazar_ozeti"),
        new("Skin piyasa istatistikleri", "SELECT skin_name, rarity_name, items_in_circulation, active_listings,\n       lowest_price, sales_count, avg_sale_price\nFROM v_skin_istatistikleri\nORDER BY sales_count DESC, lowest_price"),
        new("Kasa olasılıkları (pencere fonksiyonu)", "SELECT case_name, skin_name, rarity_name, weight, chance_percent\nFROM v_kasa_olasiliklari\nORDER BY case_id, chance_percent DESC"),
        new("Koleksiyon değerleri", "SELECT display_name, item_count, estimated_value, balance\nFROM v_kullanici_koleksiyonlari\nORDER BY estimated_value DESC"),
        new("Bakiye hareketleri ve nedenleri", "SELECT u.\"DisplayName\", m.reason, m.delta, m.balance_after, m.sale_id,\n       m.case_opening_id, m.created_at\nFROM bakiye_hareketleri AS m\nJOIN kullanicilar AS u ON u.\"Id\" = m.user_id\nORDER BY m.id DESC\nLIMIT 30"),
        new("Kim kimden ne aldı?", "SELECT sa.id, sk.name AS skin, seller.\"DisplayName\" AS satici,\n       buyer.\"DisplayName\" AS alici, l.price, sa.commission, sa.created_at\nFROM satislar AS sa\nJOIN ilanlar AS l ON l.id = sa.listing_id\nJOIN envanter_esyalari AS i ON i.id = l.item_id\nJOIN skinler AS sk ON sk.id = i.skin_id\nJOIN kullanicilar AS seller ON seller.\"Id\" = l.seller_id\nJOIN kullanicilar AS buyer ON buyer.\"Id\" = sa.buyer_id\nORDER BY sa.id DESC"),
        new("Aşınma durumuna göre eşyalar", "SELECT w.name AS durum, w.min_wear, w.max_wear, count(i.id) AS esya_sayisi\nFROM asinma_durumlari AS w\nLEFT JOIN envanter_esyalari AS i ON asinma_durumu(i.wear) = w.code\nGROUP BY w.code, w.name, w.min_wear, w.max_wear\nORDER BY w.min_wear"),
        new("Nadirlik dağılımı", "SELECT r.name AS nadirlik, r.color, count(DISTINCT s.id) AS skin, count(i.id) AS esya\nFROM nadirlikler AS r\nLEFT JOIN skinler AS s ON s.rarity_id = r.id\nLEFT JOIN envanter_esyalari AS i ON i.skin_id = s.id\nGROUP BY r.id\nORDER BY r.sort_order"),
        new("Günlük ödül serileri", "SELECT u.\"DisplayName\", count(*) AS gun, sum(d.amount) AS toplam,\n       odul_serisi(u.\"Id\") AS guncel_seri\nFROM gunluk_oduller AS d\nJOIN kullanicilar AS u ON u.\"Id\" = d.user_id\nGROUP BY u.\"Id\"\nORDER BY toplam DESC"),
        new("Son denetim kayıtları (JSONB)", "SELECT table_name, operation, row_key, new_data ->> 'status' AS yeni_durum,\n       old_data ->> 'price' AS eski_fiyat, new_data ->> 'price' AS yeni_fiyat, changed_at\nFROM denetim_kaydi\nORDER BY id DESC\nLIMIT 20"),
        new("Pazar sorgusunun planı", "EXPLAIN SELECT l.id, l.price\nFROM ilanlar AS l\nWHERE l.status = 'active'\nORDER BY l.price"),
        new("Kullanıcılar ve rolleri (view)", "SELECT gorunen_ad, eposta, roller, bakiye, esya_sayisi, aktif, gecmisi_var\nFROM v_kullanici_listesi\nORDER BY gorunen_ad"),
        new("Rapor fonksiyonu: kategori satışları", "SELECT *\nFROM rapor_kategori_satislari(yerel_bugun() - 30, yerel_bugun())"),
        new("Stored procedure ve fonksiyon listesi", "SELECT p.proname AS ad,\n       CASE p.prokind WHEN 'p' THEN 'procedure' ELSE 'fonksiyon' END AS tur,\n       pg_get_function_identity_arguments(p.oid) AS parametreler,\n       obj_description(p.oid, 'pg_proc') AS aciklama\nFROM pg_proc AS p\nWHERE p.pronamespace = 'skin_pazar'::regnamespace\nORDER BY 2 DESC, 1"),
        new("Tablolar ve satır sayıları", "SELECT * FROM tablo_ozeti()")
    ];
}
