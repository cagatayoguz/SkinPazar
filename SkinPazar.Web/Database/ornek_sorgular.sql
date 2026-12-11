-- =====================================================================
-- Kasa · Örnek sorgular (pgAdmin Query Tool veya psql ile çalıştırın)
-- Aynı sorgular uygulamada Yönetim → SQL konsolu'nda da hazır gelir.
-- Tablo adları Türkçedir (003_turkce_tablo_adlari.sql).
-- =====================================================================
SET search_path TO skin_pazar, pg_catalog;

-- 1. Pazar özeti (view)
SELECT * FROM v_market_summary;

-- 2. Skin piyasa istatistikleri
SELECT skin_name, rarity_name, items_in_circulation, active_listings,
       lowest_price, sales_count, avg_sale_price
FROM v_skin_market_stats
ORDER BY sales_count DESC, lowest_price;

-- 3. Kasa olasılıkları (pencere fonksiyonu)
SELECT case_name, skin_name, rarity_name, weight, chance_percent
FROM v_case_odds
ORDER BY case_id, chance_percent DESC;

-- 4. Koleksiyon değerleri
SELECT display_name, item_count, estimated_value, balance
FROM v_user_collections
ORDER BY estimated_value DESC;

-- 5. Bakiye hareketleri ve nedenleri
SELECT u."DisplayName", m.reason, m.delta, m.balance_after, m.sale_id,
       m.case_opening_id, m.created_at
FROM bakiye_hareketleri AS m
JOIN kullanicilar AS u ON u."Id" = m.user_id
ORDER BY m.id DESC
LIMIT 30;

-- 6. Kim kimden ne aldı?
SELECT sa.id, sk.name AS skin, seller."DisplayName" AS satici,
       buyer."DisplayName" AS alici, l.price, sa.commission, sa.created_at
FROM satislar AS sa
JOIN ilanlar AS l ON l.id = sa.listing_id
JOIN envanter_esyalari AS i ON i.id = l.item_id
JOIN skinler AS sk ON sk.id = i.skin_id
JOIN kullanicilar AS seller ON seller."Id" = l.seller_id
JOIN kullanicilar AS buyer ON buyer."Id" = sa.buyer_id
ORDER BY sa.id DESC;

-- 7. Aşınma durumuna göre eşyalar
SELECT w.name AS durum, w.min_wear, w.max_wear, count(i.id) AS esya_sayisi
FROM asinma_durumlari AS w
LEFT JOIN envanter_esyalari AS i ON wear_condition_of(i.wear) = w.code
GROUP BY w.code, w.name, w.min_wear, w.max_wear
ORDER BY w.min_wear;

-- 8. Nadirlik dağılımı
SELECT r.name AS nadirlik, r.color, count(DISTINCT s.id) AS skin, count(i.id) AS esya
FROM nadirlikler AS r
LEFT JOIN skinler AS s ON s.rarity_id = r.id
LEFT JOIN envanter_esyalari AS i ON i.skin_id = s.id
GROUP BY r.id
ORDER BY r.sort_order;

-- 9. Günlük ödül serileri
SELECT u."DisplayName", count(*) AS gun, sum(d.amount) AS toplam,
       reward_streak(u."Id") AS guncel_seri
FROM gunluk_oduller AS d
JOIN kullanicilar AS u ON u."Id" = d.user_id
GROUP BY u."Id"
ORDER BY toplam DESC;

-- 10. Son denetim kayıtları (JSONB)
SELECT table_name, operation, row_key, new_data ->> 'status' AS yeni_durum,
       old_data ->> 'price' AS eski_fiyat, new_data ->> 'price' AS yeni_fiyat, changed_at
FROM denetim_kaydi
ORDER BY id DESC
LIMIT 20;

-- 11. Pazar sorgusunun planı
EXPLAIN SELECT l.id, l.price
FROM ilanlar AS l
WHERE l.status = 'active'
ORDER BY l.price;

-- 12. Tablolar ve satır sayıları
SELECT * FROM table_overview();

-- ---------------------------------------------------------------------
-- Kısıt gösterimleri: her biri hata verir ve ROLLBACK ile geri alınır.
-- ---------------------------------------------------------------------
BEGIN;
-- Aşınma aralıkları çakışamaz (EXCLUDE USING gist):
INSERT INTO asinma_durumlari VALUES ('XX', 'Deneme', 0.10, 0.20);
ROLLBACK;

BEGIN;
-- Kasa rengi #rrggbb biçiminde olmalı (CHECK + düzenli ifade):
INSERT INTO kasalar (name, price, color) VALUES ('Hatalı Kasa', 10, 'mor');
ROLLBACK;

BEGIN;
-- Kullanılan bir skin silinemez (FOREIGN KEY ... ON DELETE RESTRICT):
DELETE FROM skinler WHERE name = 'Nebula';
ROLLBACK;

-- Tüm tablolar ve Türkçe adları:
SELECT table_name, row_count, description FROM table_overview();

-- Procedure / fonksiyon tanımlarını görmek için:
SELECT pg_get_functiondef('skin_pazar.open_case(integer,text)'::regprocedure);
SELECT pg_get_functiondef('skin_pazar.claim_daily_reward(text)'::regprocedure);
SELECT pg_get_functiondef('skin_pazar.audit_row()'::regprocedure);
