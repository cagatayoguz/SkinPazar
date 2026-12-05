# Oyun İçi Dijital Eşya (Skin) Pazar ve Takas Sistemi

Kasa, BMT-311 Veritabanı Yönetim Sistemleri dersi için geliştirilmiş bir ASP.NET Core MVC ve PostgreSQL uygulamasıdır. Pazar, envanter, birebir takas, işlem geçmişi ve yönetim ekranları Türkçedir. KP (Kasa Puanı) sanal bakiye birimidir. Skin adları kurgusaldır ve görseller uygulama içinde yerel olarak sunulur.

Kasa kendi veri modelini ve `skin_pazar` PostgreSQL şemasını kullanır. Şema iki sürümlü migration ile kurulur: `001_initial.sql` temel pazar ve takası, `002_kasa_ve_raporlar.sql` kasa açma, nadirlik, aşınma durumları, günlük ödül, favoriler, denetim kaydı ve raporlama view'larını ekler.

## Sürüm 2'de neler var?

| Özellik | Veritabanı tarafı | Arayüz |
|---|---|---|
| **Kasa açma** | `cases`, `case_contents` (çoka çok, ağırlıklı), `case_openings`; `open_case()` fonksiyonu ağırlıklı rastgele seçim yapar, bakiyeyi düşer ve eşyayı tek transaction'da üretir | Kasalar sayfası, olasılık listesi, dönen makara animasyonu, son çıkanlar |
| **Nadirlik** | `rarities` tablosu, `skins.rarity_id` FK (3NF) | Renkli kart çerçeveleri, nadirlik filtresi ve sıralaması |
| **Aşınma durumları** | `wear_conditions` tablosu, aralıkların çakışmasını engelleyen `EXCLUDE USING gist` kısıtı, `wear_condition_of()` fonksiyonu | Fabrikadan Yeni / Az Aşınmış … rozetleri ve filtresi |
| **Bakiye hareketinin nedeni** | `balance_movements.reason`, `sale_id`, `case_opening_id`; trigger nedeni transaction'a özel ayardan (`set_config`) okur. Eski kayıtlar migration sırasında satışlardan geriye dönük doldurulur | İşlem Geçmişi'nde neden ve kaynak sütunu |
| **Günlük ödül ve seri** | `daily_rewards` (bileşik PK: kullanıcı + gün), `claim_daily_reward()`, `reward_streak()` (gaps-and-islands, pencere fonksiyonu) | Üst menüde 🎁 Günlük ödül / 🔥 seri |
| **Favoriler** | `favorites` (kullanıcı–skin çoka çok), `toggle_favorite()` | Kartlarda ♥, "Yalnızca favorilerim" filtresi |
| **Takas iptali ve geçersizlik** | `cancel_trade` procedure'ü; `inventory_expire_trades` trigger'ı, sahibi değişen eşyanın bekleyen tekliflerini `expired` yapar | "Teklifi geri çek" düğmesi, yeni durumlar |
| **Denetim kaydı** | `audit_log` + genel `audit_row()` trigger fonksiyonu, değişiklikleri JSONB olarak 7 tabloda kaydeder; işlemi yapan kullanıcı da yazılır | Yönetim → Denetim kaydı (yalnızca değişen alanlar) |
| **Raporlama** | `v_market_summary`, `v_skin_market_stats`, `v_user_collections`, `v_case_odds`, `v_category_summary` view'ları; `table_overview()` | Pazar özeti şeridi, skin detay sayfası ve fiyat grafiği, yönetim panosu |
| **Şema belgeleri** | Bütün tablolar, önemli sütunlar, view ve fonksiyonlar için `COMMENT ON` açıklamaları | Yönetim → Veritabanı şeması (canlı `pg_catalog` gezgini) |
| **SQL konsolu** | `READ ONLY` transaction, 3 sn `statement_timeout`, her zaman `ROLLBACK` | Yönetim → SQL konsolu, 12 hazır sorgu |
| **Ayarlar** | `market_settings.daily_reward`, `streak_bonus`; `update_market_settings` procedure'ü | Yönetim panosunda ayar formu |

## Visual Studio ile kurulum

1. PostgreSQL sunucusunu başlatın. Bu proje PostgreSQL 18.4 üzerinde denendi. Visual Studio 2022'de **ASP.NET ve web geliştirme** iş yükünün ve .NET 8 SDK'nın yüklü olduğunu kontrol edin. Proje .NET 8, ASP.NET Core Identity EF Core 8.0.29 ve Npgsql EF Core 8.0.11 kullanır.
2. PostgreSQL'de yeni ve boş bir veritabanı oluşturun. Aşağıdaki komutları psql'de yöneticiyle, örneğin `psql -h localhost -U postgres -d postgres` ile açtığınız oturumda çalıştırın. pgAdmin kullanıyorsanız **Login/Group Roles** bölümünden rol ve parola tanımlayıp **Databases** bölümünden veritabanını o role ait olarak oluşturabilirsiniz.

   ```sql
   CREATE ROLE skin_pazar_app LOGIN;
   \password skin_pazar_app
   CREATE DATABASE skin_pazar OWNER skin_pazar_app;
   ```

   Windows'ta `psql` komutu bulunmuyorsa PostgreSQL kurulumundaki `bin` klasörünü kullanın. PostgreSQL 18'in varsayılan konumu için komut `& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -h localhost -U postgres -d postgres` şeklindedir.

3. `SkinPazar.sln` dosyasını açın. **Solution Explorer → SkinPazar.Web → Manage User Secrets** menüsüyle `secrets.json` dosyasını açın. Dosyada boş bir `{}` varsa dosyanın tamamını aşağıdaki örnekle değiştirin. Mevcut ayarlar varsa `ConnectionStrings` bölümüne yalnızca `SkinPazar` anahtarını ekleyin veya güncelleyin. Yer tutucu yerine rol için belirlediğiniz parolayı, gerekiyorsa sunucunuzun host ve portunu yazın.

   ```json
   {
     "ConnectionStrings": {
       "SkinPazar": "Host=localhost;Port=5432;Database=skin_pazar;Username=skin_pazar_app;Password=PAROLANIZ"
     }
   }
   ```

   PowerShell kullanıyorsanız bağlantıyı şu şekilde kaydedebilirsiniz. Kimlik bilgisi penceresinde PostgreSQL rolünün parolasını girin. Bağlantı dizesi oluşturucu, paroladaki ayraçları da doğru şekilde işler.

   ```powershell
   cd .\SkinPazar
   $skinCredential = Get-Credential -UserName skin_pazar_app -Message "PostgreSQL parolası"
   $skinConnection = [System.Data.Common.DbConnectionStringBuilder]::new()
   $skinConnection.set_ConnectionString("Host=localhost;Port=5432;Database=skin_pazar;Username=skin_pazar_app")
   $skinConnection["Password"] = $skinCredential.GetNetworkCredential().Password
   dotnet user-secrets set "ConnectionStrings:SkinPazar" ($skinConnection.get_ConnectionString()) --project .\SkinPazar.Web
   ```

4. **SkinPazar.Web** projesini başlangıç projesi ve başlatma profili olarak seçin. **F5** ile açın. Terminalden başlatmak için `SkinPazar` dizininde şu komutları çalıştırın.

   ```powershell
   dotnet build .\SkinPazar.sln
   dotnet run --project .\SkinPazar.Web --launch-profile SkinPazar.Web
   ```

   Adres [http://localhost:5187](http://localhost:5187). İlk açılışta uygulama, tabloları, indeksleri, procedure'leri ve trigger'ları tek transaction içinde kurar. Sürüm 1 ile kurulmuş bir veritabanında yalnızca `002_kasa_ve_raporlar.sql` çalışır; mevcut satışlar, sahiplik ve bakiyeler korunur. Şema sürümü ve demo yüklemesi ayrı birer kayıtla izlenir. Tekrar başlatma, mevcut satışları, sahipliği ve bakiyeyi korur. DDL içeren ilk kurulum için bağlantı rolünün veritabanında şema oluşturma yetkisi olmalıdır.

Geliştirme dışında bağlantıyı `ConnectionStrings__SkinPazar` ortam değişkeniyle sağlayın. Demo yalnızca `Development` profilinde yüklenir. Gerekirse geliştirmede `Demo__Enabled=false` ayarıyla demo yüklemesini kapatabilirsiniz.

## Ders demosu

İlk kurulumda 4 kategori, 6 katalog skini, 10 tekil eşya, 8 aktif ilan ve 3 kasa (Başlangıç 45 KP, Mor Rüya 120 KP, Efsane 350 KP) eklenir. Sürüm 1'den güncellenen demo veritabanına kasalar bir sonraki açılışta eklenir. Aşağıdaki yerel **demo hesaplarının** ortak parolası `KasaDemo!311` şeklindedir.

| Hesap | Rol | İlk bakiye |
|---|---|---:|
| `aylin@demo.test` | Standart Kullanıcı | 1.250,00 KP |
| `bora@demo.test` | Standart Kullanıcı | 1.050,00 KP |
| `yonetici@demo.test` | Yönetici | 50.000,00 KP |

1. **Satın alma.** Aylin ile giriş yapın. Pazar'da `Nebula` arayın ve Bora'nın **184,50 KP**, float **0,076400** olan ilanını satın alın. Envanterim'de yeni eşyayı, İşlem Geçmişi'nde **9,23 KP** komisyonu ve bakiye hareketini görün. Aylin'in yeni bakiyesi **1.065,50 KP**, Bora'nınki **1.225,27 KP** olur.
2. **Yetersiz bakiye.** Aylin ile **Zümrüt Pençe** ilanına (**2.490,00 KP**) satın alma isteği gönderin. Ekran yetersiz bakiye mesajını gösterir ve ilan açık kalır.
3. **İlan CRUD.** Envanterim'de boştaki bir eşyayı ilana koyun. Aynı karttan fiyatı güncelleyin ve Pazar'da yeni fiyatı görün. **İlanı kaldır** işlemi kaydı `cancelled` durumuna alır. Takas örneğinden önce kullanılan eşyayı boşa çıkarmış olun.
4. **Takas.** Aylin ile Takaslar'da Bora'yı seçip **Envanteri göster**'e basın. Aylin'in **Kızıl Kıvılcım** (0,057100) eşyasını Bora'nın **Derin Akıntı** (0,218700) eşyası karşılığında teklif edin. Ayrı oturumda Bora ile giriş yapıp **Kabul et**'e basın. İki envanterde de yeni sahipliği ve Takaslar ekranında kabul durumunu görün. Reddetme seçeneği eşya sahipliğini değiştirmeden teklifi kapatır.
5. **Kasa açma.** Aylin ile Kasalar'dan **Başlangıç Kasası**'nı açın. Makara durunca çıkan eşya, nadirliği ve float değeri görünür. Envanterim'de yeni eşyayı, İşlem Geçmişi'nde **Kasa açma** nedenli −45,00 KP hareketini görün. Olasılıklar kasa sayfasında `v_case_odds` view'ından gelir.
6. **Günlük ödül.** Üst menüdeki **🎁 Günlük ödül** düğmesine basın: 50 KP yüklenir ve düğme **🔥 1 gün** serisine dönüşür. Aynı gün ikinci deneme veritabanı tarafından reddedilir (`reward_claimed`). Seri arttıkça ödül her gün 10 KP büyür (en fazla 6 gün).
7. **Favoriler ve skin sayfası.** Bir karttaki ♥ ile skini favorilere ekleyin, filtrede **Yalnızca favorilerim**'i işaretleyin. Skin adına tıklayınca istatistikler, satış geçmişi grafiği ve skinin çıktığı kasalar görünür.
8. **Takasın geçersiz kalması.** Aylin, aynı eşyayla Bora'ya iki teklif göndersin. Bora birini kabul edince diğeri `inventory_expire_trades` trigger'ı ile **Geçersiz kaldı** durumuna geçer. Gönderen, bekleyen teklifini **Teklifi geri çek** ile iptal edebilir.
9. **Yönetim.** Yönetici ile bir deneme kategorisi ve skin ekleyin, düzenleyin ve önce skini, sonra kategoriyi silin. Envanterde kullanılan **Nebula** skinini silmeyi deneyerek ilişki koruması mesajını gösterin. Standart kullanıcılar Yönetim menüsünü görmez ve sayfaya erişemez. Aynı ekranda komisyon oranını değiştirin; **Denetim kaydı** sekmesinde eski ve yeni değeri, işlemi yapan yöneticiyle birlikte görün. **Veritabanı şeması** sekmesi tüm tabloları, sütunları, kısıtları, indeksleri, view'ları, procedure/fonksiyonları ve trigger'ları canlı listeler. **SQL konsolu**'nda hazır sorgulardan birini seçip çalıştırın; `DELETE` gibi yazma komutları salt okunur transaction tarafından reddedilir.

## Şema ve işlem kuralları

```mermaid
erDiagram
    AspNetUsers ||--|| wallets : "cüzdan"
    wallets ||--o{ balance_movements : "hareket"
    categories ||--o{ skins : "katalog"
    rarities ||--o{ skins : "nadirlik"
    cases ||--o{ case_contents : "içerik"
    skins ||--o{ case_contents : "kasada"
    cases ||--o{ case_openings : "açılış"
    AspNetUsers ||--o{ case_openings : "açan"
    inventory_items ||--o| case_openings : "çıkan eşya"
    sales ||--o{ balance_movements : "kaynak"
    case_openings ||--o{ balance_movements : "kaynak"
    AspNetUsers ||--o{ daily_rewards : "günlük ödül"
    AspNetUsers ||--o{ favorites : "favori"
    skins ||--o{ favorites : "favorilenen"
    AspNetUsers ||--o{ audit_log : "işlemi yapan"
    skins ||--o{ inventory_items : "tekil eşya"
    AspNetUsers ||--o{ inventory_items : "güncel sahip"
    inventory_items ||--o{ listings : "ilan geçmişi"
    AspNetUsers ||--o{ listings : "satıcı"
    listings ||--o| sales : "satış"
    AspNetUsers ||--o{ sales : "alıcı"
    AspNetUsers ||--o{ trade_offers : "gönderen veya alıcı"
    inventory_items ||--o{ trade_offers : "verilen veya istenen"
```

- **3NF.** Kategori adı `categories` tablosunda, skin adı ve görsel seçimi `skins` tablosunda tutulur. `inventory_items` tekil eşyanın sahibi, katalog referansı ve aşınmasını saklar. Satıcı ve geçmiş fiyat `listings` tablosundadır. Satış kaydı fiyatı kopyalamadan ilanın kimliğini, alıcıyı, işlem anını ve uygulanan parasal komisyonu saklar. Bakiye hareketinin işlem sonrası tutarı tarihsel bir değerdir.
- **Kısıtlar.** PostgreSQL PK/FK/UNIQUE/CHECK kısıtları ilişki bütünlüğünü, kategori ve skin adlarının tekilliğini, aşınmanın 0–1 aralığını, pozitif fiyatı ve negatif olmayan bakiyeyi korur. Kısmi UNIQUE indeks, tekil eşya başına bir aktif ilana izin verir. Koruyucu FK'ler kullanılan katalog kayıtlarının silinmesini engeller. Para ve aşınma PostgreSQL'de `NUMERIC`, C# tarafında `decimal` olarak işlenir.
- **Satış.** `buy_listing`, `inventory_items`, `listings`, `wallets`, `market_settings` ve `sales` ile çalışır. İlan ve eşya kilit altında yeniden okunur, cüzdanlar kullanıcı kimliği sırasıyla kilitlenir. `market_settings.commission_rate` tek oran kaynağıdır (demo %5). Procedure oranı uygulayıp komisyonu `sales.commission` olarak ayırır ve satıcıya net tutarı yükler. Uygulama, geçmiş ekranında kaydedilen fiyat ve komisyonu kullanır.
- **Takas.** `send_trade`, `accept_trade` ve `reject_trade` teklifleri `trade_offers` tablosunda yönetir. Gönderme ve kabul, iki `inventory_items` satırını kimlik sırasıyla kilitler ve `listings` tablosunda aktif ilan kontrolü yapar. Kabulde iki sahiplik ve teklif durumu aynı transaction'da güncellenir.
- **İlanlar.** `create_listing` ve `manage_listing`, sahipliği denetlerken aynı envanter satırı kilidini alır. Böylece fiyat değişikliği ve ilan verme/kaldırma, satın alma ve takasla tutarlı çalışır. Satın alma isteği gösterilen fiyatı gönderir ve procedure güncel fiyat değiştiyse işlemi reddeder.
- **Kasa açma.** `open_case` kasayı ve cüzdanı kilitler, bakiyeyi kontrol eder, `ORDER BY -ln(1 - random()) / weight LIMIT 1` ile ağırlığa orantılı bir skin seçer (Efraimidis–Spirakis yöntemi), `random()²` ile float üretir, `inventory_items` ve `case_openings` satırlarını ekler ve bakiyeyi düşer. Ödenen fiyat, kasa fiyatı sonradan değişebileceği için `case_openings.price_paid` olarak tarihsel tutulur. 1000 açılışlık denemede çıkma oranları tanımlı olasılıklara ±%2 içinde uydu.
- **Oturum bağlamı.** `set_actor` ve `set_movement`, `set_config(..., true)` ile yalnızca o transaction'da geçerli ayarlar yazar. `log_balance` ve `audit_row` trigger'ları bu ayarları okuyarak hareketin nedenini, kaynağını ve işlemi yapan kullanıcıyı kaydeder.
- **Aşınma durumları.** `wear_conditions` aralıkları `numrange` üzerinde `EXCLUDE USING gist (... WITH &&)` kısıtıyla çakışamaz. Eşyanın durumu saklanmaz, float değerinden hesaplanır; böylece tekrar eden veri oluşmaz.
- **Trigger'lar.** `users_open_wallet`, `AspNetUsers` kaydı oluştuğunda `wallets` satırını açar. `wallets_log_balance`, bakiye değişince `balance_movements` tablosuna farkı, yeni bakiyeyi, nedeni ve kaynak kaydı yazar. `inventory_expire_trades`, sahibi değişen eşyanın bekleyen tekliflerini geçersiz kılar. `*_audit` trigger'ları katalog, ilan, takas, kasa ve ayar değişikliklerini `audit_log` tablosuna yazar. Satın alma başarısız olduğunda bu hareketler, devir ve satış kaydı işlemle birlikte geri alınır.

### PostgreSQL'de gösterim

pgAdmin'in **Schemas → skin_pazar → Tables / Procedures / Functions** düğümleri ve `wallets` altındaki **Triggers** üzerinden yapıları açabilirsiniz. İşlem Geçmişi ekranındaki hareketleri şu sorgularla karşılaştırın.

```sql
SELECT pg_get_functiondef('skin_pazar.buy_listing(integer,text,numeric)'::regprocedure);
SELECT pg_get_functiondef('skin_pazar.accept_trade(integer,text)'::regprocedure);
SELECT pg_get_triggerdef(oid) FROM pg_trigger
WHERE tgrelid = 'skin_pazar.wallets'::regclass AND tgname = 'wallets_log_balance';

SELECT s.id, l.item_id, l.price, s.commission, s.created_at
FROM skin_pazar.sales AS s
JOIN skin_pazar.listings AS l ON l.id = s.listing_id
ORDER BY s.id DESC;

SELECT "DisplayName", reason, delta, balance_after, sale_id, case_opening_id, created_at
FROM skin_pazar.balance_movements AS m
JOIN skin_pazar."AspNetUsers" AS u ON u."Id" = m.user_id
ORDER BY m.id DESC;

SELECT * FROM skin_pazar.v_case_odds ORDER BY case_id, chance_percent DESC;
SELECT * FROM skin_pazar.table_overview();
```

Daha fazla hazır sorgu ve kısıt gösterimi [ornek_sorgular.sql](SkinPazar.Web/Database/ornek_sorgular.sql) dosyasındadır.

## Doğrulama

Yerel PostgreSQL 18.4 örneğinde kayıt ve rol erişimi, pazar filtreleri ve sıralama, ilan ve katalog CRUD işlemleri, satın alma, yetersiz bakiye, kendi ilanını satın alma, takas kabulü ve reddi denendi. Kabulden önce ilana konan bir eşyanın takası reddedildi. İlan kaldırıldıktan sonra aynı teklif kabul edildi ve iki eşyanın sahipliği değişti.

Eşzamanlı satın alma testinde iki ayrı oturumun aynı eşyanın kilidinde beklediği PostgreSQL üzerinden doğrulandı. Bir istek başarılı oldu ve tek satış kaydı ile iki bakiye hareketi oluştu. Uygulamayı yeniden başlatınca demo kayıtları, bakiyeler, sahiplik ve işlem geçmişi korundu. Pazar ekranı Chrome'da 1440 ve 390 piksel genişlikte kontrol edildi.

Sürüm 2 migration'ı, sürüm 1 verisi bulunan bir veritabanında ve boş bir veritabanında PostgreSQL 16 üzerinde denendi: eski bakiye hareketlerinin nedenleri satışlardan doğru çıkarıldı, kasa açma, günlük ödül serisi, takas iptali ve otomatik geçersizlik, favoriler, ayar güncelleme ve denetim kaydı çalıştı. EXCLUDE, CHECK ve FK kısıtları hatalı girişleri reddetti. Uygulamanın kullandığı bütün SQL sorguları aynı veritabanında çalıştırılarak sütun adları ve tipleri doğrulandı.

## Kaynak dosyalar

- [SkinPazar.sln](SkinPazar.sln) Visual Studio çözümü.
- [001_initial.sql](SkinPazar.Web/Database/001_initial.sql) Şema, kısıtlar, procedure'ler ve trigger'lar.
- [002_kasa_ve_raporlar.sql](SkinPazar.Web/Database/002_kasa_ve_raporlar.sql) Kasa, nadirlik, aşınma durumu, günlük ödül, favori, denetim kaydı, view'lar ve açıklamalar.
- [ornek_sorgular.sql](SkinPazar.Web/Database/ornek_sorgular.sql) pgAdmin veya psql için gösterim sorguları.
- [DatabaseSetup.cs](SkinPazar.Web/Data/DatabaseSetup.cs) Sürümlü şema kurulumu ve geliştirme verileri.
- [Services](SkinPazar.Web/Services) Uygulama iş akışları, Identity ve SQL çağrıları.
- [Views](SkinPazar.Web/Views) Razor sayfaları. Yerel [skin görselleri](SkinPazar.Web/wwwroot/images/skins.png) ImageGen ile üretildi.

<details>
<summary>ImageGen üretim istemi</summary>

```text
Create a single polished 3x2 contact sheet of six ORIGINAL fictional video game cosmetic inventory assets, orthographic product renders, no text no logos, grouped in six equal rectangular cells with exact spacing, no dividers. 3 columns by 2 rows, landscape canvas 1536x1024 or similar 3:2 ratio. Every cell has the SAME flat opaque nearly black navy backdrop #111522, and exactly one object fully within its cell with ample 12 percent inner padding, never crossing its cell bounds. Objects angled dynamically, high-end 3D materials, understated rim lighting. Top row left: sleek violet and silver futuristic sci-fi energy rifle with circuit patterns, muzzle left. Top middle: angular lavender-black short fantasy curved blade with mint glints. Top right: compact fictional ocean-teal and graphite futuristic energy sidearm. Bottom left: red/copper and burnt orange fictional energy rifle. Bottom middle: emerald and obsidian tactical game gauntlets shown as a pair with fingerless construction. Bottom right: hot magenta and cobalt patterned compact fictional energy sidearm. Nonfunctional game items, no ammunition or schematic, original shapes, no comparisons to any existing brand or game. No hands, no characters, no floor, no environment, no UI; clean product packshots designed to be cropped into six equal cells.
```

</details>
