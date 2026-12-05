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
    public async Task InitializeAsync(bool seedDemo)
    {
        await ApplySchemaAsync();

        // Rol ve demo kurulumunu aynı veritabanına açılan diğer örneklerle sırala.
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(311, 2)");
        foreach (var name in new[] { Roles.Member, Roles.Admin })
        {
            if (!await roles.RoleExistsAsync(name))
                EnsureIdentity(await roles.CreateAsync(new IdentityRole(name)));
        }

        if (seedDemo && !await db.Database.SqlQueryRaw<int>("SELECT id AS \"Value\" FROM skin_pazar.demo_seed").AnyAsync())
            await SeedDemoAsync();

        await transaction.CommitAsync();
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
            CREATE TABLE IF NOT EXISTS skin_pazar.schema_versions (
                version integer PRIMARY KEY, applied_at timestamptz NOT NULL DEFAULT now()
            );
            """;
        await command.ExecuteNonQueryAsync();
        command.CommandText = "SELECT EXISTS (SELECT 1 FROM skin_pazar.schema_versions WHERE version = 1)";
        if (await command.ExecuteScalarAsync() is false)
        {
            await using var stream = typeof(DatabaseSetup).Assembly
                .GetManifestResourceStream("SkinPazar.Web.Database.001_initial.sql")
                ?? throw new InvalidOperationException("001_initial.sql kaynak dosyası bulunamadı.");
            using var reader = new StreamReader(stream);
            command.CommandText = await reader.ReadToEndAsync();
            await command.ExecuteNonQueryAsync();
            command.CommandText = "INSERT INTO skin_pazar.schema_versions (version) VALUES (1)";
            await command.ExecuteNonQueryAsync();
        }
        await transaction.CommitAsync();
    }

    private async Task SeedDemoAsync()
    {
        var aylin = await CreateDemoUserAsync("aylin@demo.test", "Aylin", Roles.Member);
        var bora = await CreateDemoUserAsync("bora@demo.test", "Bora", Roles.Member);
        var admin = await CreateDemoUserAsync("yonetici@demo.test", "Demo Yönetici", Roles.Admin);

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE skin_pazar.wallets SET balance = CASE
                WHEN user_id = {aylin.Id} THEN 1250.00
                WHEN user_id = {bora.Id} THEN 1050.00
                ELSE 50000.00 END
            WHERE user_id IN ({aylin.Id}, {bora.Id}, {admin.Id})
            """);

        var rifles = new Category { Name = "Tüfek" };
        var blades = new Category { Name = "Bıçak" };
        var sidearms = new Category { Name = "Tabanca" };
        var gloves = new Category { Name = "Eldiven" };
        var violet = new Skin { Name = "Nebula", Category = rifles, ImageKey = "violet" };
        var blade = new Skin { Name = "Gece Yarası", Category = blades, ImageKey = "blade" };
        var tide = new Skin { Name = "Derin Akıntı", Category = sidearms, ImageKey = "tide" };
        var ember = new Skin { Name = "Kızıl Kıvılcım", Category = rifles, ImageKey = "ember" };
        var gauntlet = new Skin { Name = "Zümrüt Pençe", Category = gloves, ImageKey = "gauntlet" };
        var pulse = new Skin { Name = "Pembe Frekans", Category = sidearms, ImageKey = "pulse" };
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
                $"CALL skin_pazar.create_listing({item.Id}, {item.OwnerId}, {price})");

        await db.Database.ExecuteSqlRawAsync("INSERT INTO skin_pazar.demo_seed (id) VALUES (1)");
    }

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
