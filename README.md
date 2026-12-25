# Oyun İçi Dijital Eşya (Skin) Pazar ve Takas Sistemi

`gercek-cs2-entegrasyonu` dalı, main özelliklerine 60 gerçek CS2 skini, silah modeli filtresi, Steam CDN görselleri ve demo cüzdan ekler. Cüzdan sağ üstten açılır. İlanları onaylamadan önce fiyatı ve kalan bakiyeyi görebilirsiniz. Bu dal [localhost:5198](http://localhost:5198) adresinde çalışır. Mevcut `skin_pazar` şemasına beşinci migration eklenir ve gerçek skinler demo kurulumunda mevcut kataloğa eklenir. [ByMykel katalog kaynağı](https://github.com/ByMykel/CSGO-API/blob/602ed76f05be284b52cdad6cc927c2c38d52a99c/public/api/en/skins.json)

Kasa, BMT-311 Veritabanı Yönetim Sistemleri dersi için geliştirilmiş bir ASP.NET Core MVC ve PostgreSQL uygulamasıdır. Pazar, envanter, birebir takas, işlem geçmişi ve yönetim ekranları Türkçedir. KP (Kasa Puanı) sanal bakiye birimidir. Kurgusal demo skinlerinin görselleri uygulama içinde, CS2 görselleri Steam CDN üzerinden sunulur.

Kasa kendi veri modelini ve `skin_pazar` PostgreSQL şemasını kullanır. Şema dört sürümlü migration ile kurulur: `001_initial.sql` temel pazar ve takası, `002_kasa_ve_raporlar.sql` kasa açma, nadirlik, aşınma durumları, günlük ödül, favoriler, denetim kaydı ve raporlama view'larını ekler, `003_turkce_tablo_adlari.sql` tüm tabloları verileri koruyarak Türkçe adlarına taşır, `004_crud_ve_raporlar.sql` procedure/fonksiyon/view adlarını Türkçeleştirir ve kategori, skin, kasa ve kullanıcı CRUD procedure'leri ile parametreli rapor fonksiyonlarını ekler.

## Sürüm 2'de neler var?

| Özellik | Veritabanı tarafı | Arayüz |
|---|---|---|
| **Kasa açma** | `kasalar`, `kasa_icerikleri` (çoka çok, ağırlıklı), `kasa_acilislari`; `kasa_ac()` fonksiyonu ağırlıklı rastgele seçim yapar, bakiyeyi düşer ve eşyayı tek transaction'da üretir | Kasalar sayfası, olasılık listesi, dönen makara animasyonu, son çıkanlar |
| **Nadirlik** | `nadirlikler` tablosu, `skinler.rarity_id` FK (3NF) | Renkli kart çerçeveleri, nadirlik filtresi ve sıralaması |
| **Aşınma durumları** | `asinma_durumlari` tablosu, aralıkların çakışmasını engelleyen `EXCLUDE USING gist` kısıtı, `asinma_durumu()` fonksiyonu | Fabrikadan Yeni / Az Aşınmış … rozetleri ve filtresi |
| **Bakiye hareketinin nedeni** | `bakiye_hareketleri.reason`, `sale_id`, `case_opening_id`; trigger nedeni transaction'a özel ayardan (`set_config`) okur. Eski kayıtlar migration sırasında satışlardan geriye dönük doldurulur | İşlem Geçmişi'nde neden ve kaynak sütunu |
| **Günlük ödül ve seri** | `gunluk_oduller` (bileşik PK: kullanıcı + gün), `gunluk_odul_al()`, `odul_serisi()` (gaps-and-islands, pencere fonksiyonu) | Üst menüde 🎁 Günlük ödül / 🔥 seri |
| **Favoriler** | `favoriler` (kullanıcı–skin çoka çok), `favori_degistir()` | Kartlarda ♥, "Yalnızca favorilerim" filtresi |
| **Takas iptali ve geçersizlik** | `takas_iptal_et` procedure'ü; `envanter_takaslari_gecersiz_kil` trigger'ı, sahibi değişen eşyanın bekleyen tekliflerini `expired` yapar | "Teklifi geri çek" düğmesi, yeni durumlar |
| **Denetim kaydı** | `denetim_kaydi` + genel `denetim_kaydi_yaz()` trigger fonksiyonu, değişiklikleri JSONB olarak 7 tabloda kaydeder; işlemi yapan kullanıcı da yazılır | Yönetim → Denetim kaydı (yalnızca değişen alanlar) |
| **Raporlama** | `v_pazar_ozeti`, `v_skin_istatistikleri`, `v_kullanici_koleksiyonlari`, `v_kasa_olasiliklari`, `v_kategori_ozeti` view'ları; `tablo_ozeti()` | Pazar özeti şeridi, skin detay sayfası ve fiyat grafiği, yönetim panosu |
| **Şema belgeleri** | Bütün tablolar, önemli sütunlar, view ve fonksiyonlar için `COMMENT ON` açıklamaları | Yönetim → Veritabanı şeması (canlı `pg_catalog` gezgini) |
| **SQL konsolu** | `READ ONLY` transaction, 3 sn `statement_timeout`, her zaman `ROLLBACK` | Yönetim → SQL konsolu, 12 hazır sorgu |
| **Ayarlar** | `pazar_ayarlari.daily_reward`, `streak_bonus`; `pazar_ayarlarini_guncelle` procedure'ü | Yönetim panosunda ayar formu |

## Ders isterleri ve projedeki karşılıkları

| İster | Projedeki karşılığı |
|---|---|
| Oracle DB veya PostgreSQL | PostgreSQL, `skin_pazar` şeması, 4 sürümlü migration |
| Java veya C# | C#, ASP.NET Core MVC (.NET 8) |
| En az 3 nesne için CRUD | **Kategori**, **Skin**, **Kasa** ve **Kullanıcı**: Yönetim panelinde ekleme, listeleme, güncelleme ve silme. Ekleme/güncelleme/silme stored procedure ile yapılır (`kategori_ekle`, `kategori_guncelle`, `kategori_sil`, `skin_*`, `kasa_*`, `kullanici_*`). Oyuncu tarafında **İlan** (`ilan_olustur`, `ilan_yonet`) ve **Takas teklifi** (`takas_gonder`, `takas_kabul_et`, `takas_reddet`, `takas_iptal_et`) |
| Web veya masaüstü uygulaması | Web uygulaması |
| Stored Procedure | 20 stored procedure ve 24 fonksiyon; tamamı Türkçe adlı ve açıklamalı (Yönetim → Veritabanı şeması). 26 tablo ve 6 view |
| Trigger | 10 trigger: cüzdan açma, bakiye hareketi kaydı, takasları geçersiz kılma ve 7 tabloda denetim kaydı |
| Normalizasyon | 3NF tasarım; Yönetim → **Normalizasyon** sekmesinde ER diyagramı, 1NF/2NF/3NF ayrıştırma örneği ve fonksiyonel bağımlılık tablosu |
| Kullanıcı giriş paneli | Giriş, kayıt ve çıkış; hatalı denemede kilitleme, pasif hesap uyarısı |
| En az 2 kullanıcı tipi | `roller` tablosu: **Standart Kullanıcı** ve **Yönetici**; yönetici kullanıcı tipini panelden değiştirebilir |
| Sorgulara arayüzden geçiş | Pazar filtreleri, skin detayı, işlem geçmişi, Yönetim → **Raporlar** (5 parametreli rapor), **SQL konsolu** (salt okunur, hazır sorgular) |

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
5. **Kasa açma.** Aylin ile Kasalar'dan **Başlangıç Kasası**'nı açın. Makara durunca çıkan eşya, nadirliği ve float değeri görünür. Envanterim'de yeni eşyayı, İşlem Geçmişi'nde **Kasa açma** nedenli −45,00 KP hareketini görün. Olasılıklar kasa sayfasında `v_kasa_olasiliklari` view'ından gelir.
6. **Günlük ödül.** Üst menüdeki **🎁 Günlük ödül** düğmesine basın: 50 KP yüklenir ve düğme **🔥 1 gün** serisine dönüşür. Aynı gün ikinci deneme veritabanı tarafından reddedilir (`reward_claimed`). Seri arttıkça ödül her gün 10 KP büyür (en fazla 6 gün).
7. **Favoriler ve skin sayfası.** Bir karttaki ♥ ile skini favorilere ekleyin, filtrede **Yalnızca favorilerim**'i işaretleyin. Skin adına tıklayınca istatistikler, satış geçmişi grafiği ve skinin çıktığı kasalar görünür.
8. **Takasın geçersiz kalması.** Aylin, aynı eşyayla Bora'ya iki teklif göndersin. Bora birini kabul edince diğeri `envanter_takaslari_gecersiz_kil` trigger'ı ile **Geçersiz kaldı** durumuna geçer. Gönderen, bekleyen teklifini **Teklifi geri çek** ile iptal edebilir.
9. **Yönetim.** Yönetici ile bir deneme kategorisi ve skin ekleyin, düzenleyin ve önce skini, sonra kategoriyi silin. Envanterde kullanılan **Nebula** skinini silmeyi deneyerek ilişki koruması mesajını gösterin. Standart kullanıcılar Yönetim menüsünü görmez ve sayfaya erişemez. Aynı ekranda komisyon oranını değiştirin; **Denetim kaydı** sekmesinde eski ve yeni değeri, işlemi yapan yöneticiyle birlikte görün. **Veritabanı şeması** sekmesi tüm tabloları, sütunları, kısıtları, indeksleri, view'ları, procedure/fonksiyonları ve trigger'ları canlı listeler. **SQL konsolu**'nda hazır sorgulardan birini seçip çalıştırın; `DELETE` gibi yazma komutları salt okunur transaction tarafından reddedilir.
10. **CRUD: Kasa ve Kullanıcı.** Yönetim → **Kasalar**'da yeni bir kasa ekleyin; skinlere ağırlık verirken olasılıkların anında değiştiğini gösterin, kaydedip Kasalar sayfasında görün. Açılmış **Başlangıç Kasası**'nı silmeyi deneyin: veritabanı reddeder (`kasa_acilmis`), kasa yalnızca pasifleştirilebilir. Yönetim → **Kullanıcılar**'da yeni bir kullanıcı ekleyin, rolünü **Yönetici** yapın, hesabı pasifleştirip o hesapla giriş denemesinin reddedildiğini gösterin, sonra geçmişi olmayan bu kullanıcıyı silin. Bora gibi işlem geçmişi olan bir kullanıcı silinemez.
11. **Raporlar ve normalizasyon.** Yönetim → **Raporlar**'da bir rapor ve tarih aralığı seçin; sayfa çalıştırılan `SELECT * FROM skin_pazar.rapor_...(...)` sorgusunu da gösterir. **Normalizasyon** sekmesinde ER diyagramını, 1NF→3NF ayrıştırma örneğini ve fonksiyonel bağımlılık tablosunu anlatın.

## Türkçe tablo adları

Sürüm 3 ile (`003_turkce_tablo_adlari.sql`) veritabanındaki bütün tablolar Türkçe adlarla anılır. Tablolar silinip yeniden yaratılmaz; `ALTER TABLE ... RENAME TO` ile yeniden adlandırılır, bu yüzden mevcut veriler, kimlikler ve ilişkiler olduğu gibi korunur. Kısıt, indeks, kimlik sekansı ve trigger adları da yeni tablo adına uyarlanır (ör. `ilanlar_pkey`, `envanter_esyalari_skin_id_fkey`, `kasalar_denetim`). View'lar tabloya OID ile bağlı olduğundan kendiliğinden yeni adları kullanır; tablo adı geçen 18 procedure/fonksiyon ise yeni adlarla yeniden oluşturulur. Denetim kaydındaki eski kayıtların tablo adları da çevrilir. Sütun, view ve procedure adları değişmedi. ASP.NET Identity tabloları uygulamada `ToTable(...)` ile Türkçe adlarına eşlenir.

| Eski ad | Türkçe ad |
|---|---|
| `AspNetUsers` | `kullanicilar` |
| `AspNetRoles` | `roller` |
| `AspNetUserRoles` | `kullanici_rolleri` |
| `AspNetUserClaims` | `kullanici_talepleri` |
| `AspNetRoleClaims` | `rol_talepleri` |
| `AspNetUserLogins` | `kullanici_girisleri` |
| `AspNetUserTokens` | `kullanici_belirtecleri` |
| `categories` | `kategoriler` |
| `rarities` | `nadirlikler` |
| `skins` | `skinler` |
| `wear_conditions` | `asinma_durumlari` |
| `wallets` | `cuzdanlar` |
| `balance_movements` | `bakiye_hareketleri` |
| `inventory_items` | `envanter_esyalari` |
| `listings` | `ilanlar` |
| `market_settings` | `pazar_ayarlari` |
| `sales` | `satislar` |
| `trade_offers` | `takas_teklifleri` |
| `case_contents` | `kasa_icerikleri` |
| `case_openings` | `kasa_acilislari` |
| `cases` | `kasalar` |
| `daily_rewards` | `gunluk_oduller` |
| `favorites` | `favoriler` |
| `audit_log` | `denetim_kaydi` |
| `demo_seed` | `demo_verisi` |
| `schema_versions` | `sema_surumleri` |

## Normalizasyon

![ER diyagramı](SkinPazar.Web/wwwroot/images/er-diyagrami.svg)

- **1NF:** Her hücre tek değer tutar, tekrar eden grup yoktur. Kasa içeriği bir hücrede liste olarak değil, `kasa_icerikleri(case_id, skin_id, weight)` satırları olarak saklanır.
- **2NF:** Bileşik anahtarlı tablolarda (`kasa_icerikleri`, `gunluk_oduller`, `favoriler`, `kullanici_rolleri`) anahtar dışı her sütun anahtarın tamamına bağlıdır; örneğin skin adı `kasa_icerikleri`'nde değil `skinler`'de durur.
- **3NF:** Geçişli bağımlılık yoktur. `ilan → eşya → skin → kategori` zinciri ayrı tablolara bölünmüştür; kategori adı, nadirlik rengi, kullanıcı bilgisi ve komisyon oranı tek bir yerde saklanır. Aşınma durumu float'tan türetildiği için saklanmaz (`asinma_durumu()`).
- **Bilinçli tarihsel değerler:** `satislar.commission`, `kasa_acilislari.price_paid` ve `bakiye_hareketleri.balance_after` işlem anındaki değeri tutar; oran veya fiyat sonradan değişse de geçmiş doğru kalır.

Ayrıntılı açıklama, normalize edilmemiş örnek tablo ve tüm fonksiyonel bağımlılıklar uygulamada **Yönetim → Normalizasyon** sayfasındadır.

## Şema ve işlem kuralları

```mermaid
erDiagram
    kullanicilar ||--|| cuzdanlar : "cüzdan"
    cuzdanlar ||--o{ bakiye_hareketleri : "hareket"
    kategoriler ||--o{ skinler : "katalog"
    nadirlikler ||--o{ skinler : "nadirlik"
    kasalar ||--o{ kasa_icerikleri : "içerik"
    skinler ||--o{ kasa_icerikleri : "kasada"
    kasalar ||--o{ kasa_acilislari : "açılış"
    kullanicilar ||--o{ kasa_acilislari : "açan"
    envanter_esyalari ||--o| kasa_acilislari : "çıkan eşya"
    satislar ||--o{ bakiye_hareketleri : "kaynak"
    kasa_acilislari ||--o{ bakiye_hareketleri : "kaynak"
    kullanicilar ||--o{ gunluk_oduller : "günlük ödül"
    kullanicilar ||--o{ favoriler : "favori"
    skinler ||--o{ favoriler : "favorilenen"
    kullanicilar ||--o{ denetim_kaydi : "işlemi yapan"
    skinler ||--o{ envanter_esyalari : "tekil eşya"
    kullanicilar ||--o{ envanter_esyalari : "güncel sahip"
    envanter_esyalari ||--o{ ilanlar : "ilan geçmişi"
    kullanicilar ||--o{ ilanlar : "satıcı"
    ilanlar ||--o| satislar : "satış"
    kullanicilar ||--o{ satislar : "alıcı"
    kullanicilar ||--o{ takas_teklifleri : "gönderen veya alıcı"
    envanter_esyalari ||--o{ takas_teklifleri : "verilen veya istenen"
```

- **3NF.** Kategori adı `kategoriler` tablosunda, skin adı ve görsel seçimi `skinler` tablosunda tutulur. `envanter_esyalari` tekil eşyanın sahibi, katalog referansı ve aşınmasını saklar. Satıcı ve geçmiş fiyat `ilanlar` tablosundadır. Satış kaydı fiyatı kopyalamadan ilanın kimliğini, alıcıyı, işlem anını ve uygulanan parasal komisyonu saklar. Bakiye hareketinin işlem sonrası tutarı tarihsel bir değerdir.
- **Kısıtlar.** PostgreSQL PK/FK/UNIQUE/CHECK kısıtları ilişki bütünlüğünü, kategori ve skin adlarının tekilliğini, aşınmanın 0–1 aralığını, pozitif fiyatı ve negatif olmayan bakiyeyi korur. Kısmi UNIQUE indeks, tekil eşya başına bir aktif ilana izin verir. Koruyucu FK'ler kullanılan katalog kayıtlarının silinmesini engeller. Para ve aşınma PostgreSQL'de `NUMERIC`, C# tarafında `decimal` olarak işlenir.
- **Satış.** `ilan_satin_al`, `envanter_esyalari`, `ilanlar`, `cuzdanlar`, `pazar_ayarlari` ve `satislar` ile çalışır. İlan ve eşya kilit altında yeniden okunur, cüzdanlar kullanıcı kimliği sırasıyla kilitlenir. `pazar_ayarlari.commission_rate` tek oran kaynağıdır (demo %5). Procedure oranı uygulayıp komisyonu `satislar.commission` olarak ayırır ve satıcıya net tutarı yükler. Uygulama, geçmiş ekranında kaydedilen fiyat ve komisyonu kullanır.
- **Takas.** `takas_gonder`, `takas_kabul_et` ve `takas_reddet` teklifleri `takas_teklifleri` tablosunda yönetir. Gönderme ve kabul, iki `envanter_esyalari` satırını kimlik sırasıyla kilitler ve `ilanlar` tablosunda aktif ilan kontrolü yapar. Kabulde iki sahiplik ve teklif durumu aynı transaction'da güncellenir.
- **İlanlar.** `ilan_olustur` ve `ilan_yonet`, sahipliği denetlerken aynı envanter satırı kilidini alır. Böylece fiyat değişikliği ve ilan verme/kaldırma, satın alma ve takasla tutarlı çalışır. Satın alma isteği gösterilen fiyatı gönderir ve procedure güncel fiyat değiştiyse işlemi reddeder.
- **Kasa açma.** `kasa_ac` kasayı ve cüzdanı kilitler, bakiyeyi kontrol eder, `ORDER BY -ln(1 - random()) / weight LIMIT 1` ile ağırlığa orantılı bir skin seçer (Efraimidis–Spirakis yöntemi), `random()²` ile float üretir, `envanter_esyalari` ve `kasa_acilislari` satırlarını ekler ve bakiyeyi düşer. Ödenen fiyat, kasa fiyatı sonradan değişebileceği için `kasa_acilislari.price_paid` olarak tarihsel tutulur. 1000 açılışlık denemede çıkma oranları tanımlı olasılıklara ±%2 içinde uydu.
- **Oturum bağlamı.** `islem_yapani_ayarla` ve `hareket_nedeni_ayarla`, `set_config(..., true)` ile yalnızca o transaction'da geçerli ayarlar yazar. `bakiye_hareketi_kaydet` ve `denetim_kaydi_yaz` trigger'ları bu ayarları okuyarak hareketin nedenini, kaynağını ve işlemi yapan kullanıcıyı kaydeder.
- **Aşınma durumları.** `asinma_durumlari` aralıkları `numrange` üzerinde `EXCLUDE USING gist (... WITH &&)` kısıtıyla çakışamaz. Eşyanın durumu saklanmaz, float değerinden hesaplanır; böylece tekrar eden veri oluşmaz.
- **Trigger'lar.** `kullanicilar_cuzdan_ac`, `kullanicilar` kaydı oluştuğunda `cuzdanlar` satırını açar. `cuzdanlar_bakiye_kaydi`, bakiye değişince `bakiye_hareketleri` tablosuna farkı, yeni bakiyeyi, nedeni ve kaynak kaydı yazar. `envanter_takaslari_gecersiz_kil`, sahibi değişen eşyanın bekleyen tekliflerini geçersiz kılar. `*_audit` trigger'ları katalog, ilan, takas, kasa ve ayar değişikliklerini `denetim_kaydi` tablosuna yazar. Satın alma başarısız olduğunda bu hareketler, devir ve satış kaydı işlemle birlikte geri alınır.

### PostgreSQL'de gösterim

pgAdmin'in **Schemas → skin_pazar → Tables / Procedures / Functions** düğümleri ve `cuzdanlar` altındaki **Triggers** üzerinden yapıları açabilirsiniz. İşlem Geçmişi ekranındaki hareketleri şu sorgularla karşılaştırın.

```sql
SELECT pg_get_functiondef('skin_pazar.ilan_satin_al(integer,text,numeric)'::regprocedure);
SELECT pg_get_functiondef('skin_pazar.takas_kabul_et(integer,text)'::regprocedure);
SELECT pg_get_triggerdef(oid) FROM pg_trigger
WHERE tgrelid = 'skin_pazar.cuzdanlar'::regclass AND tgname = 'cuzdanlar_bakiye_kaydi';

SELECT s.id, l.item_id, l.price, s.commission, s.created_at
FROM skin_pazar.satislar AS s
JOIN skin_pazar.ilanlar AS l ON l.id = s.listing_id
ORDER BY s.id DESC;

SELECT "DisplayName", reason, delta, balance_after, sale_id, case_opening_id, created_at
FROM skin_pazar.bakiye_hareketleri AS m
JOIN skin_pazar.kullanicilar AS u ON u."Id" = m.user_id
ORDER BY m.id DESC;

SELECT * FROM skin_pazar.v_kasa_olasiliklari ORDER BY case_id, chance_percent DESC;
SELECT * FROM skin_pazar.tablo_ozeti();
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
- [003_turkce_tablo_adlari.sql](SkinPazar.Web/Database/003_turkce_tablo_adlari.sql) Tabloları, kısıtları, indeksleri ve trigger'ları verileri koruyarak Türkçe adlarına taşır.
- [004_crud_ve_raporlar.sql](SkinPazar.Web/Database/004_crud_ve_raporlar.sql) Türkçe procedure/fonksiyon/view adları, CRUD procedure'leri ve rapor fonksiyonları.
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
