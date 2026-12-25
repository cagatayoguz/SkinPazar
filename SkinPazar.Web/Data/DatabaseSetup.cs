using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SkinPazar.Web.Models;

namespace SkinPazar.Web.Data;

public sealed class DatabaseSetup(
    MarketDbContext db,
    NpgsqlDataSource dataSource,
    RoleManager<IdentityRole> roles,
    UserManager<AppUser> users)
{
    // Sürüm numarası ve gömülü SQL dosyası. Yeni değişiklik yeni bir dosya ve satırla eklenir.
    private static readonly (int Version, string File)[] Migrations =
    [
        (1, "001_initial.sql"),
        (2, "002_kasa_ve_raporlar.sql"),
        (3, "003_turkce_tablo_adlari.sql"),
        (4, "004_crud_ve_raporlar.sql"),
        (5, "005_cs2_ve_cuzdan.sql"),
        (6, "006_cs2_demo_esleme.sql")
    ];

    public async Task InitializeAsync(bool seedDemo)
    {
        await ApplySchemaAsync();

        // Rol ve demo kurulumunu aynı veritabanına açılan diğer örneklerle sırala.
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(311, 2)");
            foreach (var name in new[] { Roles.Member, Roles.Admin })
            {
                if (!await roles.RoleExistsAsync(name))
                    EnsureIdentity(await roles.CreateAsync(new IdentityRole(name)));
            }

            if (seedDemo)
            {
                if (!await SeedDoneAsync(1))
                    await SeedDemoAsync();
                if (!await SeedDoneAsync(2))
                    await SeedCasesAsync();
                if (!await SeedDoneAsync(3))
                    await SeedCs2Async();
            }

            if (await SeedDoneAsync(3) && !await SeedDoneAsync(4))
            {
                await db.Database.ExecuteSqlRawAsync("CALL skin_pazar.cs2_demo_skinlerini_tasi()");
                await db.Database.ExecuteSqlRawAsync("INSERT INTO skin_pazar.demo_verisi (id) VALUES (4)");
            }

            await transaction.CommitAsync();
        }

        Ui.Conditions = await db.WearConditions.AsNoTracking().OrderBy(c => c.MinWear).ToListAsync();
    }

    private async Task ApplySchemaAsync()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT pg_advisory_xact_lock(311, 1);
            CREATE SCHEMA IF NOT EXISTS skin_pazar;
            -- Sürüm tablosu Türkçe adına taşınır (003 öncesi kurulan veritabanları için).
            ALTER TABLE IF EXISTS skin_pazar.schema_versions RENAME TO sema_surumleri;
            ALTER INDEX IF EXISTS skin_pazar.schema_versions_pkey RENAME TO sema_surumleri_pkey;
            CREATE TABLE IF NOT EXISTS skin_pazar.sema_surumleri (
                version integer PRIMARY KEY, applied_at timestamptz NOT NULL DEFAULT now()
            );
            """;
        await command.ExecuteNonQueryAsync();

        foreach (var (version, file) in Migrations)
        {
            command.CommandText = $"SELECT EXISTS (SELECT 1 FROM skin_pazar.sema_surumleri WHERE version = {version})";
            if (await command.ExecuteScalarAsync() is true)
                continue;

            await using var stream = typeof(DatabaseSetup).Assembly
                .GetManifestResourceStream($"SkinPazar.Web.Database.{file}")
                ?? throw new InvalidOperationException($"{file} kaynak dosyası bulunamadı.");
            using var reader = new StreamReader(stream);
            command.CommandText = await reader.ReadToEndAsync();
            await command.ExecuteNonQueryAsync();
            command.CommandText = $"INSERT INTO skin_pazar.sema_surumleri (version) VALUES ({version})";
            await command.ExecuteNonQueryAsync();
        }
        await transaction.CommitAsync();
    }

    private async Task<bool> SeedDoneAsync(int step) =>
        await db.Database.SqlQuery<int>($"SELECT id AS \"Value\" FROM skin_pazar.demo_verisi WHERE id = {step}")
            .ToListAsync() is { Count: > 0 };

    private async Task SeedDemoAsync()
    {
        var aylin = await CreateDemoUserAsync("aylin@demo.test", "Aylin", Roles.Member);
        var bora = await CreateDemoUserAsync("bora@demo.test", "Bora", Roles.Member);
        var admin = await CreateDemoUserAsync("yonetici@demo.test", "Demo Yönetici", Roles.Admin);

        // Başlangıç bakiyeleri "deposit" nedeniyle hareket olarak kaydedilir.
        await db.Database.ExecuteSqlRawAsync("SELECT skin_pazar.hareket_nedeni_ayarla('deposit', NULL, NULL)");
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE skin_pazar.cuzdanlar SET balance = CASE
                WHEN user_id = {aylin.Id} THEN 1250.00
                WHEN user_id = {bora.Id} THEN 1050.00
                ELSE 50000.00 END
            WHERE user_id IN ({aylin.Id}, {bora.Id}, {admin.Id})
            """);
        await db.Database.ExecuteSqlRawAsync("SELECT skin_pazar.hareket_nedeni_ayarla(NULL, NULL, NULL)");

        var rarity = await db.Rarities.AsNoTracking().ToDictionaryAsync(r => r.Name, r => r.Id);
        var rifles = new Category { Name = "Tüfek" };
        var blades = new Category { Name = "Bıçak" };
        var sidearms = new Category { Name = "Tabanca" };
        var gloves = new Category { Name = "Eldiven" };
        var violet = new Skin { Name = "Nebula", Category = rifles, ImageKey = "violet", RarityId = rarity["Örtülü"] };
        var blade = new Skin { Name = "Gece Yarası", Category = blades, ImageKey = "blade", RarityId = rarity["Nadir Özel"] };
        var tide = new Skin { Name = "Derin Akıntı", Category = sidearms, ImageKey = "tide", RarityId = rarity["Askeri Sınıf"] };
        var ember = new Skin { Name = "Kızıl Kıvılcım", Category = rifles, ImageKey = "ember", RarityId = rarity["Gizli"] };
        var gauntlet = new Skin { Name = "Zümrüt Pençe", Category = gloves, ImageKey = "gauntlet", RarityId = rarity["Nadir Özel"] };
        var pulse = new Skin { Name = "Pembe Frekans", Category = sidearms, ImageKey = "pulse", RarityId = rarity["Kısıtlı"] };
        var offers = new (InventoryItem Item, decimal Price)[]
        {
            (Item(violet, bora, 0.076400m), 184.50m),
            (Item(blade, aylin, 0.024800m), 465m),
            (Item(tide, bora, 0.134200m), 92.75m),
            (Item(ember, aylin, 0.287300m), 138m),
            (Item(gauntlet, bora, 0.158600m), 2490m),
            (Item(pulse, aylin, 0.093100m), 122.50m),
            (Item(violet, aylin, 0.347000m), 145m),
            (Item(blade, bora, 0.188800m), 315m)
        };

        db.InventoryItems.AddRange(offers.Select(offer => offer.Item));
        db.InventoryItems.AddRange(Item(ember, aylin, 0.057100m), Item(tide, bora, 0.218700m));
        await db.SaveChangesAsync();

        foreach (var (item, price) in offers)
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"CALL skin_pazar.ilan_olustur({item.Id}, {item.OwnerId}, {price})");

        await db.Database.ExecuteSqlRawAsync("INSERT INTO skin_pazar.demo_verisi (id) VALUES (1)");
    }

    // Kasalar mevcut demo skinlerine adlarıyla bağlanır; eski kurulumlara da eklenebilir.
    private async Task SeedCasesAsync()
    {
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO skin_pazar.kasalar (name, description, price, color) VALUES
                ('Başlangıç Kasası', 'Her kategoriden bir parça. İlk kasanı burada aç.', 45.00, '#8ce5bc'),
                ('Mor Rüya Kasası', 'Mor ve pembe tonlarda enerji silahları.', 120.00, '#b48cff'),
                ('Efsane Kasası', 'Nadir Özel bıçak ve eldivenler için en yüksek şans.', 350.00, '#e4ae39')
            ON CONFLICT DO NOTHING;

            INSERT INTO skin_pazar.kasa_icerikleri (case_id, skin_id, weight)
            SELECT c.id, s.id, w.weight
            FROM (VALUES
                ('Başlangıç Kasası', 'Derin Akıntı', 400), ('Başlangıç Kasası', 'Pembe Frekans', 250),
                ('Başlangıç Kasası', 'Kızıl Kıvılcım', 180), ('Başlangıç Kasası', 'Nebula', 120),
                ('Başlangıç Kasası', 'Gece Yarası', 30), ('Başlangıç Kasası', 'Zümrüt Pençe', 20),
                ('Mor Rüya Kasası', 'Pembe Frekans', 450), ('Mor Rüya Kasası', 'Nebula', 350),
                ('Mor Rüya Kasası', 'Gece Yarası', 200),
                ('Efsane Kasası', 'Kızıl Kıvılcım', 350), ('Efsane Kasası', 'Nebula', 300),
                ('Efsane Kasası', 'Gece Yarası', 200), ('Efsane Kasası', 'Zümrüt Pençe', 150)
            ) AS w (case_name, skin_name, weight)
            JOIN skin_pazar.kasalar AS c ON c.name = w.case_name
            JOIN skin_pazar.skinler AS s ON s.name = w.skin_name
            ON CONFLICT DO NOTHING;

            INSERT INTO skin_pazar.demo_verisi (id) VALUES (2);
            """);
    }

    private async Task SeedCs2Async()
    {
        await using var source = typeof(DatabaseSetup).Assembly.GetManifestResourceStream("SkinPazar.Web.Database.Cs2Skins.json")
            ?? throw new InvalidOperationException("CS2 kataloğu bulunamadı.");
        var rows = await JsonSerializer.DeserializeAsync<Cs2Seed[]>(source, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException("CS2 kataloğu okunamadı.");
        var categories = (await db.Categories.ToListAsync()).ToDictionary(category => category.Name, StringComparer.OrdinalIgnoreCase);
        var rarities = await db.Rarities.ToDictionaryAsync(rarity => rarity.Name);
        var skins = await db.Skins.ToDictionaryAsync(skin => skin.Name, StringComparer.OrdinalIgnoreCase);
        var aylin = await users.FindByEmailAsync("aylin@demo.test") ?? throw new InvalidOperationException("Demo hesabı bulunamadı.");
        var bora = await users.FindByEmailAsync("bora@demo.test") ?? throw new InvalidOperationException("Demo hesabı bulunamadı.");
        var offers = new List<(InventoryItem Item, decimal Price)>();
        for (var index = 0; index < rows.Length; index++)
        {
            var row = rows[index];
            if (skins.ContainsKey(row.Name))
                continue;
            if (!categories.TryGetValue(row.Category, out var category))
            {
                category = new Category { Name = row.Category };
                categories.Add(row.Category, category);
            }
            var rarity = row.Rarity switch
            {
                "Contraband" => "Kaçak",
                "Extraordinary" => "Nadir Özel",
                "Covert" => "Örtülü",
                "Classified" => "Gizli",
                "Restricted" => "Kısıtlı",
                _ => "Askeri Sınıf"
            };
            var skin = new Skin
            {
                Name = row.Name, Category = category, Rarity = rarities[rarity],
                ExternalId = row.SourceId, ImageUrl = row.ImageUrl,
                WeaponType = row.Name.Split(" | ", 2)[0].TrimStart('★', ' '),
                ImageKey = row.Category switch { "Bıçak" => "blade", "Eldiven" => "gauntlet", "Tabanca" => "tide", _ => "violet" }
            };
            var wear = decimal.Round(row.MinimumWear + (row.MaximumWear - row.MinimumWear) * ((2 + index * 7 % 15) / 20m), 6);
            offers.Add((Item(skin, index % 2 == 0 ? aylin : bora, wear), row.Price));
        }

        db.InventoryItems.AddRange(offers.Select(offer => offer.Item));
        await db.SaveChangesAsync();
        foreach (var (item, price) in offers)
            await db.Database.ExecuteSqlInterpolatedAsync($"CALL skin_pazar.ilan_olustur({item.Id}, {item.OwnerId}, {price})");

        await db.Database.ExecuteSqlRawAsync("INSERT INTO skin_pazar.demo_verisi (id) VALUES (3)");
    }

    private sealed record Cs2Seed(string SourceId, string Name, string Category, string Rarity,
        string ImageUrl, decimal MinimumWear, decimal MaximumWear, decimal Price);

    private async Task<AppUser> CreateDemoUserAsync(string email, string displayName, string role)
    {
        if (await users.FindByEmailAsync(email) is not null)
            throw new InvalidOperationException($"Demo hesabı için ayrılan adres kullanımda: {email}");

        var user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, DisplayName = displayName };
        EnsureIdentity(await users.CreateAsync(user, "KasaDemo!311"));
        EnsureIdentity(await users.AddToRoleAsync(user, role));
        return user;
    }

    private static InventoryItem Item(Skin skin, AppUser owner, decimal wear) =>
        new() { Skin = skin, OwnerId = owner.Id, Wear = wear };

    private static void EnsureIdentity(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Description)));
    }
}
