using System.Diagnostics;
using Npgsql;
using NpgsqlTypes;
using SkinPazar.Web.Models;

namespace SkinPazar.Web.Services;

// Raporlar veritabanındaki parametreli fonksiyonlardan (rapor_*) okunur.
// Fonksiyon adı yalnızca aşağıdaki listeden seçilebilir; tarih ve adet parametre olarak gönderilir.
public sealed class ReportService(NpgsqlDataSource dataSource)
{
    public static IReadOnlyList<ReportDefinition> Reports { get; } =
    [
        new("gunluk", "Günlük satışlar", "Seçilen aralıkta her gün için satış sayısı, işlem hacmi ve komisyon.",
            "rapor_gunluk_satislar", false),
        new("kategori", "Kategoriye göre satışlar", "Kategori başına satış sayısı, hacim ve toplam hacimdeki pay.",
            "rapor_kategori_satislari", false),
        new("skin", "En çok satan skinler", "Satış sayısına göre sıralama (rank pencere fonksiyonu).",
            "rapor_en_cok_satan_skinler", true),
        new("kasa", "Kasa performansı", "Kasa başına açılış sayısı, gelir, farklı oyuncu ve en nadir çıkan eşya.",
            "rapor_kasa_performansi", false),
        new("kullanici", "Kullanıcı aktivitesi", "Kullanıcı başına alım, satış, kasa açılışı ve bakiye giriş/çıkışı.",
            "rapor_kullanici_aktivitesi", false)
    ];

    public async Task<ReportPage> RunAsync(ReportForm form)
    {
        var today = DateTime.Today;
        form.Bitis ??= today;
        form.Baslangic ??= form.Bitis.Value.AddDays(-29);
        form.Adet ??= 10;

        var selected = Reports.FirstOrDefault(r => r.Key == form.Rapor);
        if (selected is null)
            return new(form, Reports, null, null, null);

        var (start, end) = (form.Baslangic.Value.Date, form.Bitis.Value.Date);
        var arguments = $"'{start:yyyy-MM-dd}', '{end:yyyy-MM-dd}'" + (selected.HasCount ? $", {form.Adet}" : "");
        var shownSql = $"SELECT * FROM skin_pazar.{selected.Function}({arguments});";

        var watch = Stopwatch.StartNew();
        try
        {
            await using var connection = await dataSource.OpenConnectionAsync();
            await using var command = new NpgsqlCommand(
                $"SELECT * FROM skin_pazar.{selected.Function}(@baslangic, @bitis{(selected.HasCount ? ", @adet" : "")})", connection);
            command.Parameters.Add(new NpgsqlParameter("baslangic", NpgsqlDbType.Date) { Value = start });
            command.Parameters.Add(new NpgsqlParameter("bitis", NpgsqlDbType.Date) { Value = end });
            if (selected.HasCount)
                command.Parameters.Add(new NpgsqlParameter("adet", NpgsqlDbType.Integer) { Value = form.Adet.Value });

            await using var reader = await command.ExecuteReaderAsync();
            var columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToList();
            var rows = new List<string[]>();
            while (await reader.ReadAsync())
            {
                var row = new string[reader.FieldCount];
                for (var i = 0; i < reader.FieldCount; i++)
                    row[i] = AdminService.Format(reader, i);
                rows.Add(row);
            }
            return new(form, Reports, selected, new(columns, rows, false, watch.ElapsedMilliseconds, null), shownSql);
        }
        catch (PostgresException exception)
        {
            var message = MarketService.Translate(exception) ?? exception.MessageText;
            return new(form, Reports, selected, new([], [], false, watch.ElapsedMilliseconds, message), shownSql);
        }
    }
}
