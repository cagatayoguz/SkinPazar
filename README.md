# Oyun İçi Dijital Eşya (Skin) Pazar ve Takas Sistemi

Kasa, BMT-311 Veritabanı Yönetim Sistemleri dersi için geliştirilmiş bir ASP.NET Core MVC ve PostgreSQL uygulamasıdır. Pazar, envanter, birebir takas, işlem geçmişi ve yönetim ekranları Türkçedir. KP (Kasa Puanı) sanal bakiye birimidir. Skin adları kurgusaldır ve görseller uygulama içinde yerel olarak sunulur.

Kasa kendi veri modelini ve `skin_pazar` PostgreSQL şemasını kullanır.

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

   Adres [http://localhost:5187](http://localhost:5187). İlk açılışta uygulama, tabloları, indeksleri, procedure'leri ve trigger'ları tek transaction içinde kurar. Şema sürümü ve demo yüklemesi ayrı birer kayıtla izlenir. Tekrar başlatma, mevcut satışları, sahipliği ve bakiyeyi korur. DDL içeren ilk kurulum için bağlantı rolünün veritabanında şema oluşturma yetkisi olmalıdır.

Geliştirme dışında bağlantıyı `ConnectionStrings__SkinPazar` ortam değişkeniyle sağlayın. Demo yalnızca `Development` profilinde yüklenir. Gerekirse geliştirmede `Demo__Enabled=false` ayarıyla demo yüklemesini kapatabilirsiniz.

## Ders demosu

İlk kurulumda 4 kategori, 6 katalog skini, 10 tekil eşya ve 8 aktif ilan eklenir. Aşağıdaki yerel **demo hesaplarının** ortak parolası `KasaDemo!311` şeklindedir.

| Hesap | Rol | İlk bakiye |
|---|---|---:|
| `aylin@demo.test` | Standart Kullanıcı | 1.250,00 KP |
| `bora@demo.test` | Standart Kullanıcı | 1.050,00 KP |
| `yonetici@demo.test` | Yönetici | 50.000,00 KP |

1. **Satın alma.** Aylin ile giriş yapın. Pazar'da `Nebula` arayın ve Bora'nın **184,50 KP**, float **0,076400** olan ilanını satın alın. Envanterim'de yeni eşyayı, İşlem Geçmişi'nde **9,23 KP** komisyonu ve bakiye hareketini görün. Aylin'in yeni bakiyesi **1.065,50 KP**, Bora'nınki **1.225,27 KP** olur.
2. **Yetersiz bakiye.** Aylin ile **Zümrüt Pençe** ilanına (**2.490,00 KP**) satın alma isteği gönderin. Ekran yetersiz bakiye mesajını gösterir ve ilan açık kalır.
3. **İlan CRUD.** Envanterim'de boştaki bir eşyayı ilana koyun. Aynı karttan fiyatı güncelleyin ve Pazar'da yeni fiyatı görün. **İlanı kaldır** işlemi kaydı `cancelled` durumuna alır. Takas örneğinden önce kullanılan eşyayı boşa çıkarmış olun.
4. **Takas.** Aylin ile Takaslar'da Bora'yı seçip **Envanteri göster**'e basın. Aylin'in **Kızıl Kıvılcım** (0,057100) eşyasını Bora'nın **Derin Akıntı** (0,218700) eşyası karşılığında teklif edin. Ayrı oturumda Bora ile giriş yapıp **Kabul et**'e basın. İki envanterde de yeni sahipliği ve Takaslar ekranında kabul durumunu görün. Reddetme seçeneği eşya sahipliğini değiştirmeden teklifi kapatır.
5. **Yönetim.** Yönetici ile bir deneme kategorisi ve skin ekleyin, düzenleyin ve önce skini, sonra kategoriyi silin. Envanterde kullanılan **Nebula** skinini silmeyi deneyerek ilişki koruması mesajını gösterin. Standart kullanıcılar Yönetim menüsünü görmez ve sayfaya erişemez.

## Şema ve işlem kuralları

```mermaid
erDiagram
    AspNetUsers ||--|| wallets : "cüzdan"
    wallets ||--o{ balance_movements : "hareket"
    categories ||--o{ skins : "katalog"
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
- **Trigger'lar.** `users_open_wallet`, `AspNetUsers` kaydı oluştuğunda `wallets` satırını açar. `wallets_log_balance`, bakiye değişince `balance_movements` tablosuna farkı ve yeni bakiyeyi yazar. Satın alma başarısız olduğunda bu hareketler, devir ve satış kaydı işlemle birlikte geri alınır.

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

SELECT "DisplayName", delta, balance_after, created_at
FROM skin_pazar.balance_movements AS m
JOIN skin_pazar."AspNetUsers" AS u ON u."Id" = m.user_id
ORDER BY m.id DESC;
```

## Doğrulama

Yerel PostgreSQL 18.4 örneğinde kayıt ve rol erişimi, pazar filtreleri ve sıralama, ilan ve katalog CRUD işlemleri, satın alma, yetersiz bakiye, kendi ilanını satın alma, takas kabulü ve reddi denendi. Kabulden önce ilana konan bir eşyanın takası reddedildi. İlan kaldırıldıktan sonra aynı teklif kabul edildi ve iki eşyanın sahipliği değişti.

Eşzamanlı satın alma testinde iki ayrı oturumun aynı eşyanın kilidinde beklediği PostgreSQL üzerinden doğrulandı. Bir istek başarılı oldu ve tek satış kaydı ile iki bakiye hareketi oluştu. Uygulamayı yeniden başlatınca demo kayıtları, bakiyeler, sahiplik ve işlem geçmişi korundu. Pazar ekranı Chrome'da 1440 ve 390 piksel genişlikte kontrol edildi.

## Kaynak dosyalar

- [SkinPazar.sln](SkinPazar.sln) Visual Studio çözümü.
- [001_initial.sql](SkinPazar.Web/Database/001_initial.sql) Şema, kısıtlar, procedure'ler ve trigger'lar.
- [DatabaseSetup.cs](SkinPazar.Web/Data/DatabaseSetup.cs) Sürümlü şema kurulumu ve geliştirme verileri.
- [Services](SkinPazar.Web/Services) Uygulama iş akışları, Identity ve SQL çağrıları.
- [Views](SkinPazar.Web/Views) Razor sayfaları. Yerel [skin görselleri](SkinPazar.Web/wwwroot/images/skins.png) ImageGen ile üretildi.

<details>
<summary>ImageGen üretim istemi</summary>

```text
Create a single polished 3x2 contact sheet of six ORIGINAL fictional video game cosmetic inventory assets, orthographic product renders, no text no logos, grouped in six equal rectangular cells with exact spacing, no dividers. 3 columns by 2 rows, landscape canvas 1536x1024 or similar 3:2 ratio. Every cell has the SAME flat opaque nearly black navy backdrop #111522, and exactly one object fully within its cell with ample 12 percent inner padding, never crossing its cell bounds. Objects angled dynamically, high-end 3D materials, understated rim lighting. Top row left: sleek violet and silver futuristic sci-fi energy rifle with circuit patterns, muzzle left. Top middle: angular lavender-black short fantasy curved blade with mint glints. Top right: compact fictional ocean-teal and graphite futuristic energy sidearm. Bottom left: red/copper and burnt orange fictional energy rifle. Bottom middle: emerald and obsidian tactical game gauntlets shown as a pair with fingerless construction. Bottom right: hot magenta and cobalt patterned compact fictional energy sidearm. Nonfunctional game items, no ammunition or schematic, original shapes, no comparisons to any existing brand or game. No hands, no characters, no floor, no environment, no UI; clean product packshots designed to be cropped into six equal cells.
```

</details>
