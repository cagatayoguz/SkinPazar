-- =====================================================================
-- 004 · Türkçe procedure/fonksiyon/view adları, CRUD procedure'leri ve raporlar
-- ---------------------------------------------------------------------
-- 1. Bölüm: mevcut rutin ve view'lar ALTER ... RENAME ile Türkçe adlarına
--    taşınır; birbirini adıyla çağıran gövdeler yeni adlarla yeniden yazılır.
--    Trigger'lar fonksiyonlara OID ile bağlı olduğu için etkilenmez.
-- 2. Bölüm: kategori, skin, kasa ve kullanıcı için CRUD procedure'leri.
-- 3. Bölüm: parametreli rapor fonksiyonları.
-- =====================================================================
SET LOCAL search_path TO skin_pazar, pg_catalog;

-- 1.1 Procedure ve fonksiyonlar
ALTER PROCEDURE accept_trade(IN p_trade integer, IN p_recipient text) RENAME TO takas_kabul_et;
ALTER FUNCTION audit_row() RENAME TO denetim_kaydi_yaz;
ALTER PROCEDURE buy_listing(IN p_listing integer, IN p_buyer text, IN p_expected_price numeric) RENAME TO ilan_satin_al;
ALTER PROCEDURE cancel_trade(IN p_trade integer, IN p_sender text) RENAME TO takas_iptal_et;
ALTER FUNCTION check_listing_price(p_price numeric) RENAME TO ilan_fiyati_kontrol;
ALTER FUNCTION check_trade_items(p_offered integer, p_requested integer, p_sender text, p_recipient text) RENAME TO takas_esyalari_kontrol;
ALTER FUNCTION claim_daily_reward(p_user text) RENAME TO gunluk_odul_al;
ALTER PROCEDURE create_listing(IN p_item integer, IN p_seller text, IN p_price numeric) RENAME TO ilan_olustur;
ALTER FUNCTION expire_stale_trades() RENAME TO eski_takaslari_gecersiz_kil;
ALTER FUNCTION local_today() RENAME TO yerel_bugun;
ALTER FUNCTION log_balance() RENAME TO bakiye_hareketi_kaydet;
ALTER PROCEDURE manage_listing(IN p_listing integer, IN p_seller text, IN p_price numeric) RENAME TO ilan_yonet;
ALTER FUNCTION open_case(p_case integer, p_user text) RENAME TO kasa_ac;
ALTER FUNCTION open_wallet() RENAME TO cuzdan_ac;
ALTER PROCEDURE reject_trade(IN p_trade integer, IN p_recipient text) RENAME TO takas_reddet;
ALTER FUNCTION reward_streak(p_user text) RENAME TO odul_serisi;
ALTER PROCEDURE send_trade(IN p_offered integer, IN p_requested integer, IN p_sender text, IN p_recipient text) RENAME TO takas_gonder;
ALTER FUNCTION set_actor(p_user text) RENAME TO islem_yapani_ayarla;
ALTER FUNCTION set_movement(p_reason text, p_sale bigint, p_opening bigint) RENAME TO hareket_nedeni_ayarla;
ALTER FUNCTION table_overview() RENAME TO tablo_ozeti;
ALTER FUNCTION toggle_favorite(p_user text, p_skin integer) RENAME TO favori_degistir;
ALTER PROCEDURE update_market_settings(IN p_actor text, IN p_rate numeric, IN p_reward numeric, IN p_bonus numeric) RENAME TO pazar_ayarlarini_guncelle;
ALTER FUNCTION wear_condition_of(p_wear numeric) RENAME TO asinma_durumu;

-- 1.2 View'lar
ALTER VIEW v_skin_market_stats RENAME TO v_skin_istatistikleri;
ALTER VIEW v_user_collections RENAME TO v_kullanici_koleksiyonlari;
ALTER VIEW v_market_summary RENAME TO v_pazar_ozeti;
ALTER VIEW v_case_odds RENAME TO v_kasa_olasiliklari;
ALTER VIEW v_category_summary RENAME TO v_kategori_ozeti;

-- 1.3 Başka bir rutini adıyla çağıran gövdeler yeni adlarla yeniden oluşturulur
CREATE OR REPLACE PROCEDURE skin_pazar.takas_kabul_et(IN p_trade integer, IN p_recipient text)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
DECLARE
    v_trade takas_teklifleri%ROWTYPE;
BEGIN
    PERFORM islem_yapani_ayarla(p_recipient);
    SELECT * INTO v_trade FROM takas_teklifleri
    WHERE id = p_trade AND recipient_id = p_recipient AND status = 'pending' FOR NO KEY UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'trade_unavailable';
    END IF;

    PERFORM takas_esyalari_kontrol(v_trade.offered_item_id, v_trade.requested_item_id, v_trade.sender_id, v_trade.recipient_id);
    UPDATE takas_teklifleri SET status = 'accepted', resolved_at = now() WHERE id = p_trade;
    UPDATE envanter_esyalari SET owner_id = v_trade.recipient_id WHERE id = v_trade.offered_item_id;
    UPDATE envanter_esyalari SET owner_id = v_trade.sender_id WHERE id = v_trade.requested_item_id;
END;
$procedure$;

CREATE OR REPLACE PROCEDURE skin_pazar.ilan_satin_al(IN p_listing integer, IN p_buyer text, IN p_expected_price numeric)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
DECLARE
    v_item integer;
    v_listing ilanlar%ROWTYPE;
    v_balance numeric(16,2);
    v_commission numeric(12,2);
    v_sale bigint;
BEGIN
    PERFORM islem_yapani_ayarla(p_buyer);
    SELECT item_id INTO v_item FROM ilanlar WHERE id = p_listing;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'listing_unavailable';
    END IF;

    PERFORM 1 FROM envanter_esyalari WHERE id = v_item FOR NO KEY UPDATE;
    SELECT * INTO v_listing FROM ilanlar WHERE id = p_listing AND status = 'active' FOR NO KEY UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'listing_unavailable';
    END IF;
    IF p_buyer = v_listing.seller_id THEN
        RAISE EXCEPTION 'own_listing';
    END IF;
    IF p_expected_price IS DISTINCT FROM v_listing.price THEN
        RAISE EXCEPTION 'price_changed';
    END IF;
    IF NOT EXISTS (SELECT 1 FROM envanter_esyalari WHERE id = v_item AND owner_id = v_listing.seller_id) THEN
        RAISE EXCEPTION 'listing_unavailable';
    END IF;

    -- Çapraz satışlar da cüzdanları aynı sırada kilitler.
    PERFORM user_id FROM cuzdanlar WHERE user_id IN (p_buyer, v_listing.seller_id)
    ORDER BY user_id FOR NO KEY UPDATE;
    SELECT balance INTO v_balance FROM cuzdanlar WHERE user_id = p_buyer;
    IF NOT FOUND OR v_balance < v_listing.price THEN
        RAISE EXCEPTION 'insufficient_balance';
    END IF;
    SELECT round(v_listing.price * commission_rate, 2) INTO STRICT v_commission
    FROM pazar_ayarlari WHERE id = 1;

    INSERT INTO satislar (listing_id, buyer_id, commission)
    VALUES (p_listing, p_buyer, v_commission) RETURNING id INTO v_sale;

    PERFORM hareket_nedeni_ayarla('purchase', v_sale, NULL);
    UPDATE cuzdanlar SET balance = balance - v_listing.price WHERE user_id = p_buyer;
    PERFORM hareket_nedeni_ayarla('sale', v_sale, NULL);
    UPDATE cuzdanlar SET balance = balance + v_listing.price - v_commission WHERE user_id = v_listing.seller_id;
    PERFORM hareket_nedeni_ayarla(NULL, NULL, NULL);

    UPDATE envanter_esyalari SET owner_id = p_buyer WHERE id = v_item;
    UPDATE ilanlar SET status = 'sold', closed_at = now() WHERE id = p_listing;
END;
$procedure$;

CREATE OR REPLACE PROCEDURE skin_pazar.takas_iptal_et(IN p_trade integer, IN p_sender text)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
BEGIN
    PERFORM islem_yapani_ayarla(p_sender);
    UPDATE takas_teklifleri SET status = 'cancelled', resolved_at = now()
    WHERE id = p_trade AND sender_id = p_sender AND status = 'pending';
    IF NOT FOUND THEN
        RAISE EXCEPTION 'trade_unavailable';
    END IF;
END;
$procedure$;

CREATE OR REPLACE FUNCTION skin_pazar.gunluk_odul_al(p_user text)
 RETURNS numeric
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $function$
DECLARE
    v_streak integer;
    v_amount numeric(12,2);
BEGIN
    PERFORM islem_yapani_ayarla(p_user);
    -- Aynı kullanıcının eşzamanlı isteklerini cüzdan kilidiyle sırala.
    PERFORM 1 FROM cuzdanlar WHERE user_id = p_user FOR NO KEY UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'reward_unavailable';
    END IF;
    IF EXISTS (SELECT 1 FROM gunluk_oduller WHERE user_id = p_user AND reward_date = yerel_bugun()) THEN
        RAISE EXCEPTION 'reward_claimed';
    END IF;

    v_streak := odul_serisi(p_user) + 1;
    SELECT daily_reward + streak_bonus * least(v_streak - 1, 6) INTO STRICT v_amount
    FROM pazar_ayarlari WHERE id = 1;

    INSERT INTO gunluk_oduller (user_id, reward_date, amount, streak)
    VALUES (p_user, yerel_bugun(), v_amount, v_streak);
    PERFORM hareket_nedeni_ayarla('daily_reward', NULL, NULL);
    UPDATE cuzdanlar SET balance = balance + v_amount WHERE user_id = p_user;
    RETURN v_amount;
END;
$function$;

CREATE OR REPLACE PROCEDURE skin_pazar.ilan_olustur(IN p_item integer, IN p_seller text, IN p_price numeric)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
BEGIN
    PERFORM islem_yapani_ayarla(p_seller);
    PERFORM ilan_fiyati_kontrol(p_price);
    PERFORM 1 FROM envanter_esyalari WHERE id = p_item AND owner_id = p_seller FOR NO KEY UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'item_not_owned';
    END IF;
    IF EXISTS (SELECT 1 FROM ilanlar WHERE item_id = p_item AND status = 'active') THEN
        RAISE EXCEPTION 'item_listed';
    END IF;
    INSERT INTO ilanlar (item_id, seller_id, price) VALUES (p_item, p_seller, p_price);
END;
$procedure$;

CREATE OR REPLACE PROCEDURE skin_pazar.ilan_yonet(IN p_listing integer, IN p_seller text, IN p_price numeric)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
DECLARE
    v_item integer;
BEGIN
    PERFORM islem_yapani_ayarla(p_seller);
    SELECT item_id INTO v_item FROM ilanlar WHERE id = p_listing AND seller_id = p_seller;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'listing_unavailable';
    END IF;

    PERFORM 1 FROM envanter_esyalari WHERE id = v_item AND owner_id = p_seller FOR NO KEY UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'listing_unavailable';
    END IF;

    IF p_price IS NULL THEN
        UPDATE ilanlar SET status = 'cancelled', closed_at = now()
        WHERE id = p_listing AND status = 'active';
    ELSE
        PERFORM ilan_fiyati_kontrol(p_price);
        UPDATE ilanlar SET price = p_price WHERE id = p_listing AND status = 'active';
    END IF;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'listing_unavailable';
    END IF;
END;
$procedure$;

CREATE OR REPLACE FUNCTION skin_pazar.kasa_ac(p_case integer, p_user text)
 RETURNS bigint
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $function$
DECLARE
    v_case kasalar%ROWTYPE;
    v_balance numeric(16,2);
    v_skin integer;
    v_item integer;
    v_opening bigint;
BEGIN
    PERFORM islem_yapani_ayarla(p_user);
    SELECT * INTO v_case FROM kasalar WHERE id = p_case AND is_active;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'case_unavailable';
    END IF;

    SELECT balance INTO v_balance FROM cuzdanlar WHERE user_id = p_user FOR NO KEY UPDATE;
    IF NOT FOUND OR v_balance < v_case.price THEN
        RAISE EXCEPTION 'insufficient_balance';
    END IF;

    -- Ağırlıklı rastgele seçim (Efraimidis–Spirakis): -ln(U) / ağırlık
    -- değeri en küçük olan satır, ağırlığıyla orantılı olasılıkla seçilir.
    SELECT skin_id INTO v_skin FROM kasa_icerikleri
    WHERE case_id = p_case
    ORDER BY -ln(1 - random()) / weight
    LIMIT 1;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'case_empty';
    END IF;

    -- U² dağılımı düşük (daha temiz) float değerlerine biraz daha sık düşer.
    INSERT INTO envanter_esyalari (skin_id, owner_id, wear)
    VALUES (v_skin, p_user, round(power(random(), 2)::numeric, 6))
    RETURNING id INTO v_item;

    INSERT INTO kasa_acilislari (case_id, user_id, item_id, price_paid)
    VALUES (p_case, p_user, v_item, v_case.price)
    RETURNING id INTO v_opening;

    PERFORM hareket_nedeni_ayarla('case_open', NULL, v_opening);
    UPDATE cuzdanlar SET balance = balance - v_case.price WHERE user_id = p_user;
    PERFORM hareket_nedeni_ayarla(NULL, NULL, NULL);
    RETURN v_opening;
END;
$function$;

CREATE OR REPLACE PROCEDURE skin_pazar.takas_reddet(IN p_trade integer, IN p_recipient text)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
BEGIN
    PERFORM islem_yapani_ayarla(p_recipient);
    UPDATE takas_teklifleri SET status = 'rejected', resolved_at = now()
    WHERE id = p_trade AND recipient_id = p_recipient AND status = 'pending';
    IF NOT FOUND THEN
        RAISE EXCEPTION 'trade_unavailable';
    END IF;
END;
$procedure$;

CREATE OR REPLACE FUNCTION skin_pazar.odul_serisi(p_user text)
 RETURNS integer
 LANGUAGE sql
 STABLE
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $function$
    WITH days AS (
        SELECT reward_date,
               reward_date - (row_number() OVER (ORDER BY reward_date))::integer AS island
        FROM gunluk_oduller WHERE user_id = p_user
    ), islands AS (
        SELECT max(reward_date) AS last_day, count(*)::integer AS length
        FROM days GROUP BY island
    )
    SELECT coalesce((SELECT length FROM islands
                     WHERE last_day >= yerel_bugun() - 1
                     ORDER BY last_day DESC LIMIT 1), 0)
$function$;

CREATE OR REPLACE PROCEDURE skin_pazar.takas_gonder(IN p_offered integer, IN p_requested integer, IN p_sender text, IN p_recipient text)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
BEGIN
    PERFORM islem_yapani_ayarla(p_sender);
    PERFORM takas_esyalari_kontrol(p_offered, p_requested, p_sender, p_recipient);
    INSERT INTO takas_teklifleri (sender_id, recipient_id, offered_item_id, requested_item_id)
    VALUES (p_sender, p_recipient, p_offered, p_requested)
    ON CONFLICT (sender_id, recipient_id, offered_item_id, requested_item_id)
        WHERE status = 'pending' DO NOTHING;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'trade_duplicate';
    END IF;
END;
$procedure$;

CREATE OR REPLACE PROCEDURE skin_pazar.pazar_ayarlarini_guncelle(IN p_actor text, IN p_rate numeric, IN p_reward numeric, IN p_bonus numeric)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
BEGIN
    PERFORM islem_yapani_ayarla(p_actor);
    IF p_rate IS NULL OR p_rate < 0 OR p_rate > 0.5 OR p_rate <> round(p_rate, 4) THEN
        RAISE EXCEPTION 'invalid_rate';
    END IF;
    IF p_reward IS NULL OR p_reward <= 0 OR p_reward > 10000 OR p_bonus IS NULL OR p_bonus < 0 OR p_bonus > 10000 THEN
        RAISE EXCEPTION 'invalid_reward';
    END IF;
    UPDATE pazar_ayarlari
    SET commission_rate = p_rate, daily_reward = round(p_reward, 2), streak_bonus = round(p_bonus, 2)
    WHERE id = 1;
END;
$procedure$;


-- =====================================================================
-- 2. Bölüm · CRUD procedure'leri
-- Her procedure işlemi yapan yöneticiyi denetim kaydı için bildirir ve
-- PostgreSQL hatalarını uygulamanın Türkçeye çevirdiği kodlara dönüştürür.
-- =====================================================================

-- 2.1 Kategoriler -----------------------------------------------------
CREATE PROCEDURE kategori_ekle(p_islem_yapan text, p_ad text)
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    PERFORM islem_yapani_ayarla(p_islem_yapan);
    IF p_ad IS NULL OR btrim(p_ad) = '' THEN
        RAISE EXCEPTION 'ad_gerekli';
    END IF;
    INSERT INTO kategoriler (name) VALUES (btrim(p_ad));
EXCEPTION
    WHEN unique_violation THEN RAISE EXCEPTION 'kategori_adi_kullaniliyor';
    WHEN string_data_right_truncation THEN RAISE EXCEPTION 'ad_cok_uzun';
END;
$$;

CREATE PROCEDURE kategori_guncelle(p_islem_yapan text, p_id integer, p_ad text)
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    PERFORM islem_yapani_ayarla(p_islem_yapan);
    IF p_ad IS NULL OR btrim(p_ad) = '' THEN
        RAISE EXCEPTION 'ad_gerekli';
    END IF;
    UPDATE kategoriler SET name = btrim(p_ad) WHERE id = p_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'kategori_bulunamadi';
    END IF;
EXCEPTION
    WHEN unique_violation THEN RAISE EXCEPTION 'kategori_adi_kullaniliyor';
    WHEN string_data_right_truncation THEN RAISE EXCEPTION 'ad_cok_uzun';
END;
$$;

CREATE PROCEDURE kategori_sil(p_islem_yapan text, p_id integer)
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    PERFORM islem_yapani_ayarla(p_islem_yapan);
    DELETE FROM kategoriler WHERE id = p_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'kategori_bulunamadi';
    END IF;
EXCEPTION
    WHEN foreign_key_violation THEN RAISE EXCEPTION 'kategori_kullaniliyor';
END;
$$;

-- 2.2 Skinler ---------------------------------------------------------
CREATE PROCEDURE skin_ekle(p_islem_yapan text, p_ad text, p_kategori integer, p_nadirlik integer, p_gorsel text)
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    PERFORM islem_yapani_ayarla(p_islem_yapan);
    IF p_ad IS NULL OR btrim(p_ad) = '' THEN
        RAISE EXCEPTION 'ad_gerekli';
    END IF;
    INSERT INTO skinler (name, category_id, rarity_id, image_key)
    VALUES (btrim(p_ad), p_kategori, p_nadirlik, p_gorsel);
EXCEPTION
    WHEN unique_violation THEN RAISE EXCEPTION 'skin_adi_kullaniliyor';
    WHEN foreign_key_violation THEN RAISE EXCEPTION 'kategori_veya_nadirlik_yok';
    WHEN check_violation OR not_null_violation THEN RAISE EXCEPTION 'gecersiz_skin_bilgisi';
    WHEN string_data_right_truncation THEN RAISE EXCEPTION 'ad_cok_uzun';
END;
$$;

CREATE PROCEDURE skin_guncelle(p_islem_yapan text, p_id integer, p_ad text, p_kategori integer, p_nadirlik integer, p_gorsel text)
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    PERFORM islem_yapani_ayarla(p_islem_yapan);
    IF p_ad IS NULL OR btrim(p_ad) = '' THEN
        RAISE EXCEPTION 'ad_gerekli';
    END IF;
    UPDATE skinler
    SET name = btrim(p_ad), category_id = p_kategori, rarity_id = p_nadirlik, image_key = p_gorsel
    WHERE id = p_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'skin_bulunamadi';
    END IF;
EXCEPTION
    WHEN unique_violation THEN RAISE EXCEPTION 'skin_adi_kullaniliyor';
    WHEN foreign_key_violation THEN RAISE EXCEPTION 'kategori_veya_nadirlik_yok';
    WHEN check_violation OR not_null_violation THEN RAISE EXCEPTION 'gecersiz_skin_bilgisi';
    WHEN string_data_right_truncation THEN RAISE EXCEPTION 'ad_cok_uzun';
END;
$$;

CREATE PROCEDURE skin_sil(p_islem_yapan text, p_id integer)
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    PERFORM islem_yapani_ayarla(p_islem_yapan);
    DELETE FROM skinler WHERE id = p_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'skin_bulunamadi';
    END IF;
EXCEPTION
    WHEN foreign_key_violation THEN RAISE EXCEPTION 'skin_kullaniliyor';
END;
$$;

-- 2.3 Kasalar ---------------------------------------------------------
-- Kasa içeriği iki dizi ile verilir: skin kimlikleri ve ağırlıkları.
-- Ağırlığı 0 olan skin kasadan çıkarılır; değişmeyen satırlara dokunulmaz.
CREATE FUNCTION kasa_icerigini_yaz(p_kasa integer, p_skinler integer[], p_agirliklar integer[]) RETURNS void
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    IF coalesce(cardinality(p_skinler), 0) <> coalesce(cardinality(p_agirliklar), 0)
       OR EXISTS (SELECT 1 FROM unnest(p_agirliklar) AS a (agirlik) WHERE agirlik IS NULL OR agirlik < 0) THEN
        RAISE EXCEPTION 'gecersiz_kasa_icerigi';
    END IF;

    DELETE FROM kasa_icerikleri AS k
    WHERE k.case_id = p_kasa
      AND NOT EXISTS (SELECT 1 FROM unnest(p_skinler, p_agirliklar) AS g (skin_id, agirlik)
                      WHERE g.skin_id = k.skin_id AND g.agirlik > 0);

    INSERT INTO kasa_icerikleri (case_id, skin_id, weight)
    SELECT p_kasa, g.skin_id, g.agirlik
    FROM unnest(p_skinler, p_agirliklar) AS g (skin_id, agirlik)
    WHERE g.agirlik > 0
    ON CONFLICT (case_id, skin_id) DO UPDATE SET weight = EXCLUDED.weight
    WHERE kasa_icerikleri.weight <> EXCLUDED.weight;
EXCEPTION
    WHEN foreign_key_violation THEN RAISE EXCEPTION 'skin_bulunamadi';
    WHEN unique_violation THEN RAISE EXCEPTION 'gecersiz_kasa_icerigi';
END;
$$;

CREATE FUNCTION kasa_bilgisi_kontrol(p_ad text, p_fiyat numeric, p_renk text) RETURNS void
LANGUAGE plpgsql IMMUTABLE AS $$
BEGIN
    IF p_ad IS NULL OR btrim(p_ad) = '' THEN
        RAISE EXCEPTION 'ad_gerekli';
    END IF;
    IF p_fiyat IS NULL OR p_fiyat <= 0 OR p_fiyat > 1000000 OR p_fiyat <> round(p_fiyat, 2) THEN
        RAISE EXCEPTION 'gecersiz_kasa_fiyati';
    END IF;
    IF p_renk IS NULL OR lower(p_renk) !~ '^#[0-9a-f]{6}$' THEN
        RAISE EXCEPTION 'gecersiz_renk';
    END IF;
END;
$$;

CREATE PROCEDURE kasa_ekle(p_islem_yapan text, p_ad text, p_aciklama text, p_fiyat numeric, p_renk text,
                           p_aktif boolean, p_skinler integer[], p_agirliklar integer[])
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
DECLARE
    v_kasa integer;
BEGIN
    PERFORM islem_yapani_ayarla(p_islem_yapan);
    PERFORM kasa_bilgisi_kontrol(p_ad, p_fiyat, p_renk);
    INSERT INTO kasalar (name, description, price, color, is_active)
    VALUES (btrim(p_ad), coalesce(btrim(p_aciklama), ''), p_fiyat, lower(p_renk), coalesce(p_aktif, true))
    RETURNING id INTO v_kasa;
    PERFORM kasa_icerigini_yaz(v_kasa, p_skinler, p_agirliklar);
    IF coalesce(p_aktif, true) AND NOT EXISTS (SELECT 1 FROM kasa_icerikleri WHERE case_id = v_kasa) THEN
        RAISE EXCEPTION 'kasa_icerigi_bos';
    END IF;
EXCEPTION
    WHEN unique_violation THEN RAISE EXCEPTION 'kasa_adi_kullaniliyor';
    WHEN string_data_right_truncation THEN RAISE EXCEPTION 'ad_cok_uzun';
END;
$$;

CREATE PROCEDURE kasa_guncelle(p_islem_yapan text, p_id integer, p_ad text, p_aciklama text, p_fiyat numeric,
                               p_renk text, p_aktif boolean, p_skinler integer[], p_agirliklar integer[])
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    PERFORM islem_yapani_ayarla(p_islem_yapan);
    PERFORM kasa_bilgisi_kontrol(p_ad, p_fiyat, p_renk);
    UPDATE kasalar
    SET name = btrim(p_ad), description = coalesce(btrim(p_aciklama), ''), price = p_fiyat,
        color = lower(p_renk), is_active = coalesce(p_aktif, true)
    WHERE id = p_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'kasa_bulunamadi';
    END IF;
    PERFORM kasa_icerigini_yaz(p_id, p_skinler, p_agirliklar);
    IF coalesce(p_aktif, true) AND NOT EXISTS (SELECT 1 FROM kasa_icerikleri WHERE case_id = p_id) THEN
        RAISE EXCEPTION 'kasa_icerigi_bos';
    END IF;
EXCEPTION
    WHEN unique_violation THEN RAISE EXCEPTION 'kasa_adi_kullaniliyor';
    WHEN string_data_right_truncation THEN RAISE EXCEPTION 'ad_cok_uzun';
END;
$$;

-- Açılmış bir kasa geçmiş kayıtları korumak için silinmez; pasifleştirilir.
CREATE PROCEDURE kasa_sil(p_islem_yapan text, p_id integer)
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    PERFORM islem_yapani_ayarla(p_islem_yapan);
    IF EXISTS (SELECT 1 FROM kasa_acilislari WHERE case_id = p_id) THEN
        RAISE EXCEPTION 'kasa_acilmis';
    END IF;
    DELETE FROM kasalar WHERE id = p_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'kasa_bulunamadi';
    END IF;
END;
$$;

-- 2.4 Kullanıcılar ----------------------------------------------------
-- Kullanıcı ekleme, parolanın güvenli özetlenmesi gerektiği için ASP.NET
-- Identity ile yapılır; cüzdanı kullanicilar_cuzdan_ac trigger'ı açar.
CREATE VIEW v_kullanici_listesi AS
SELECT u."Id" AS kullanici_id,
       u."DisplayName" AS gorunen_ad,
       u."Email" AS eposta,
       coalesce((SELECT string_agg(r."Name", ', ' ORDER BY r."Name")
                 FROM kullanici_rolleri AS ur JOIN roller AS r ON r."Id" = ur."RoleId"
                 WHERE ur."UserId" = u."Id"), '') AS roller,
       coalesce(w.balance, 0) AS bakiye,
       (SELECT count(*) FROM envanter_esyalari AS i WHERE i.owner_id = u."Id") AS esya_sayisi,
       (u."LockoutEnd" IS NULL OR u."LockoutEnd" <= now()) AS aktif,
       (EXISTS (SELECT 1 FROM bakiye_hareketleri AS m WHERE m.user_id = u."Id")
        OR EXISTS (SELECT 1 FROM envanter_esyalari AS i WHERE i.owner_id = u."Id")
        OR EXISTS (SELECT 1 FROM ilanlar AS l WHERE l.seller_id = u."Id")
        OR EXISTS (SELECT 1 FROM takas_teklifleri AS t WHERE u."Id" IN (t.sender_id, t.recipient_id))) AS gecmisi_var
FROM kullanicilar AS u
LEFT JOIN cuzdanlar AS w ON w.user_id = u."Id";

CREATE FUNCTION yonetici_sayisi(p_haric text) RETURNS integer
LANGUAGE sql STABLE SET search_path = pg_catalog, skin_pazar AS $$
    SELECT count(*)::integer
    FROM kullanici_rolleri AS ur
    JOIN roller AS r ON r."Id" = ur."RoleId"
    JOIN kullanicilar AS u ON u."Id" = ur."UserId"
    WHERE r."Name" = 'Yönetici'
      AND u."Id" <> coalesce(p_haric, '')
      AND (u."LockoutEnd" IS NULL OR u."LockoutEnd" <= now())
$$;

CREATE PROCEDURE kullanici_guncelle(p_islem_yapan text, p_id text, p_gorunen_ad text, p_rol text)
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
DECLARE
    v_rol text;
    v_eski_rol text;
BEGIN
    PERFORM islem_yapani_ayarla(p_islem_yapan);
    IF NOT EXISTS (SELECT 1 FROM kullanicilar WHERE "Id" = p_id) THEN
        RAISE EXCEPTION 'kullanici_bulunamadi';
    END IF;
    IF p_gorunen_ad IS NULL OR length(btrim(p_gorunen_ad)) NOT BETWEEN 2 AND 50 THEN
        RAISE EXCEPTION 'gecersiz_gorunen_ad';
    END IF;
    SELECT "Id" INTO v_rol FROM roller WHERE "Name" = p_rol;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'rol_bulunamadi';
    END IF;
    SELECT r."Name" INTO v_eski_rol FROM kullanici_rolleri AS ur JOIN roller AS r ON r."Id" = ur."RoleId"
    WHERE ur."UserId" = p_id ORDER BY r."Name" DESC LIMIT 1;
    IF v_eski_rol = 'Yönetici' AND p_rol <> 'Yönetici' AND yonetici_sayisi(p_id) = 0 THEN
        RAISE EXCEPTION 'son_yonetici';
    END IF;

    UPDATE kullanicilar SET "DisplayName" = btrim(p_gorunen_ad) WHERE "Id" = p_id;
    IF v_eski_rol IS DISTINCT FROM p_rol THEN
        DELETE FROM kullanici_rolleri WHERE "UserId" = p_id;
        INSERT INTO kullanici_rolleri ("UserId", "RoleId") VALUES (p_id, v_rol);
        -- Güvenlik damgası değişince kullanıcının oturumu yeni rolle yenilenir.
        UPDATE kullanicilar SET "SecurityStamp" = gen_random_uuid()::text,
                                "ConcurrencyStamp" = gen_random_uuid()::text
        WHERE "Id" = p_id;
    END IF;
END;
$$;

CREATE PROCEDURE kullanici_durum_degistir(p_islem_yapan text, p_id text, p_aktif boolean)
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    PERFORM islem_yapani_ayarla(p_islem_yapan);
    IF p_id = p_islem_yapan THEN
        RAISE EXCEPTION 'kendi_hesabiniz';
    END IF;
    IF NOT p_aktif AND EXISTS (SELECT 1 FROM kullanici_rolleri AS ur JOIN roller AS r ON r."Id" = ur."RoleId"
                               WHERE ur."UserId" = p_id AND r."Name" = 'Yönetici')
       AND yonetici_sayisi(p_id) = 0 THEN
        RAISE EXCEPTION 'son_yonetici';
    END IF;
    UPDATE kullanicilar
    SET "LockoutEnabled" = true,
        "LockoutEnd" = CASE WHEN p_aktif THEN NULL ELSE '9999-12-31 00:00:00+00'::timestamptz END,
        "AccessFailedCount" = 0,
        "SecurityStamp" = gen_random_uuid()::text,
        "ConcurrencyStamp" = gen_random_uuid()::text
    WHERE "Id" = p_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'kullanici_bulunamadi';
    END IF;
END;
$$;

-- İşlem geçmişi olan kullanıcı silinmez (satış, takas ve bakiye kayıtları
-- korunur); bu durumda hesap pasifleştirilir.
CREATE PROCEDURE kullanici_sil(p_islem_yapan text, p_id text)
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
DECLARE
    v_kullanici v_kullanici_listesi%ROWTYPE;
BEGIN
    PERFORM islem_yapani_ayarla(p_islem_yapan);
    IF p_id = p_islem_yapan THEN
        RAISE EXCEPTION 'kendi_hesabiniz';
    END IF;
    SELECT * INTO v_kullanici FROM v_kullanici_listesi WHERE kullanici_id = p_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'kullanici_bulunamadi';
    END IF;
    IF v_kullanici.gecmisi_var
       OR EXISTS (SELECT 1 FROM satislar WHERE buyer_id = p_id)
       OR EXISTS (SELECT 1 FROM kasa_acilislari WHERE user_id = p_id)
       OR EXISTS (SELECT 1 FROM gunluk_oduller WHERE user_id = p_id) THEN
        RAISE EXCEPTION 'kullanici_gecmisi_var';
    END IF;
    IF v_kullanici.roller LIKE '%Yönetici%' AND yonetici_sayisi(p_id) = 0 THEN
        RAISE EXCEPTION 'son_yonetici';
    END IF;
    DELETE FROM cuzdanlar WHERE user_id = p_id;
    DELETE FROM kullanicilar WHERE "Id" = p_id;
END;
$$;

-- =====================================================================
-- 3. Bölüm · Parametreli rapor fonksiyonları (tarihler İstanbul saatine göre)
-- =====================================================================
CREATE FUNCTION rapor_tarih_kontrol(p_baslangic date, p_bitis date) RETURNS void
LANGUAGE plpgsql IMMUTABLE AS $$
BEGIN
    IF p_baslangic IS NULL OR p_bitis IS NULL OR p_baslangic > p_bitis OR p_bitis - p_baslangic > 366 THEN
        RAISE EXCEPTION 'gecersiz_tarih_araligi';
    END IF;
END;
$$;

CREATE FUNCTION rapor_gunluk_satislar(p_baslangic date, p_bitis date)
RETURNS TABLE (gun date, satis_sayisi bigint, hacim numeric, komisyon numeric, ortalama_fiyat numeric)
LANGUAGE plpgsql STABLE SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    PERFORM rapor_tarih_kontrol(p_baslangic, p_bitis);
    RETURN QUERY
    SELECT g.gun::date,
           count(s.id),
           coalesce(sum(l.price), 0)::numeric(16,2),
           coalesce(sum(s.commission), 0)::numeric(16,2),
           round(avg(l.price), 2)
    FROM generate_series(p_baslangic, p_bitis, interval '1 day') AS g (gun)
    LEFT JOIN satislar AS s ON (s.created_at AT TIME ZONE 'Europe/Istanbul')::date = g.gun::date
    LEFT JOIN ilanlar AS l ON l.id = s.listing_id
    GROUP BY g.gun
    ORDER BY g.gun;
END;
$$;

CREATE FUNCTION rapor_kategori_satislari(p_baslangic date, p_bitis date)
RETURNS TABLE (kategori text, satis_sayisi bigint, hacim numeric, ortalama_fiyat numeric, pay_yuzde numeric)
LANGUAGE plpgsql STABLE SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    PERFORM rapor_tarih_kontrol(p_baslangic, p_bitis);
    RETURN QUERY
    WITH donem AS (
        SELECT sk.category_id, l.price
        FROM satislar AS s
        JOIN ilanlar AS l ON l.id = s.listing_id
        JOIN envanter_esyalari AS i ON i.id = l.item_id
        JOIN skinler AS sk ON sk.id = i.skin_id
        WHERE (s.created_at AT TIME ZONE 'Europe/Istanbul')::date BETWEEN p_baslangic AND p_bitis
    )
    SELECT c.name::text,
           count(d.price),
           coalesce(sum(d.price), 0)::numeric(16,2),
           round(avg(d.price), 2),
           round(100.0 * coalesce(sum(d.price), 0) / nullif(sum(sum(d.price)) OVER (), 0), 1)
    FROM kategoriler AS c
    LEFT JOIN donem AS d ON d.category_id = c.id
    GROUP BY c.id, c.name
    ORDER BY 3 DESC, 1;
END;
$$;

CREATE FUNCTION rapor_en_cok_satan_skinler(p_baslangic date, p_bitis date, p_adet integer)
RETURNS TABLE (sira bigint, skin text, nadirlik text, satis_sayisi bigint, hacim numeric, en_dusuk numeric, en_yuksek numeric)
LANGUAGE plpgsql STABLE SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    PERFORM rapor_tarih_kontrol(p_baslangic, p_bitis);
    IF p_adet IS NULL OR p_adet NOT BETWEEN 1 AND 100 THEN
        RAISE EXCEPTION 'gecersiz_adet';
    END IF;
    RETURN QUERY
    SELECT rank() OVER (ORDER BY count(*) DESC, sum(l.price) DESC),
           sk.name::text, r.name::text, count(*), sum(l.price)::numeric(16,2), min(l.price), max(l.price)
    FROM satislar AS s
    JOIN ilanlar AS l ON l.id = s.listing_id
    JOIN envanter_esyalari AS i ON i.id = l.item_id
    JOIN skinler AS sk ON sk.id = i.skin_id
    JOIN nadirlikler AS r ON r.id = sk.rarity_id
    WHERE (s.created_at AT TIME ZONE 'Europe/Istanbul')::date BETWEEN p_baslangic AND p_bitis
    GROUP BY sk.id, sk.name, r.name
    ORDER BY 1, 2
    LIMIT p_adet;
END;
$$;

CREATE FUNCTION rapor_kasa_performansi(p_baslangic date, p_bitis date)
RETURNS TABLE (kasa text, aktif boolean, acilis_sayisi bigint, gelir numeric, farkli_oyuncu bigint, en_nadir_cikan text)
LANGUAGE plpgsql STABLE SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    PERFORM rapor_tarih_kontrol(p_baslangic, p_bitis);
    RETURN QUERY
    WITH donem AS (
        SELECT o.case_id, o.user_id, o.price_paid, sk.name AS skin, r.sort_order
        FROM kasa_acilislari AS o
        JOIN envanter_esyalari AS i ON i.id = o.item_id
        JOIN skinler AS sk ON sk.id = i.skin_id
        JOIN nadirlikler AS r ON r.id = sk.rarity_id
        WHERE (o.created_at AT TIME ZONE 'Europe/Istanbul')::date BETWEEN p_baslangic AND p_bitis
    )
    SELECT k.name::text, k.is_active,
           count(d.case_id),
           coalesce(sum(d.price_paid), 0)::numeric(16,2),
           count(DISTINCT d.user_id),
           (SELECT d2.skin::text FROM donem AS d2 WHERE d2.case_id = k.id ORDER BY d2.sort_order DESC, d2.skin LIMIT 1)
    FROM kasalar AS k
    LEFT JOIN donem AS d ON d.case_id = k.id
    GROUP BY k.id, k.name, k.is_active
    ORDER BY 4 DESC, 1;
END;
$$;

CREATE FUNCTION rapor_kullanici_aktivitesi(p_baslangic date, p_bitis date)
RETURNS TABLE (kullanici text, alim bigint, satis bigint, kasa_acilisi bigint, giris numeric, cikis numeric, net numeric)
LANGUAGE plpgsql STABLE SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    PERFORM rapor_tarih_kontrol(p_baslangic, p_bitis);
    RETURN QUERY
    WITH donem AS (
        SELECT * FROM bakiye_hareketleri
        WHERE (created_at AT TIME ZONE 'Europe/Istanbul')::date BETWEEN p_baslangic AND p_bitis
    )
    SELECT u."DisplayName"::text,
           count(*) FILTER (WHERE d.reason = 'purchase'),
           count(*) FILTER (WHERE d.reason = 'sale'),
           count(*) FILTER (WHERE d.reason = 'case_open'),
           coalesce(sum(d.delta) FILTER (WHERE d.delta > 0), 0)::numeric(16,2),
           coalesce(-sum(d.delta) FILTER (WHERE d.delta < 0), 0)::numeric(16,2),
           coalesce(sum(d.delta), 0)::numeric(16,2)
    FROM kullanicilar AS u
    LEFT JOIN donem AS d ON d.user_id = u."Id"
    GROUP BY u."Id", u."DisplayName"
    ORDER BY count(d.id) FILTER (WHERE d.reason IN ('purchase', 'sale', 'case_open')) DESC, 1;
END;
$$;

-- =====================================================================
-- 4. Açıklamalar
-- =====================================================================
COMMENT ON PROCEDURE kategori_ekle(text, text) IS 'Kategori ekler (CRUD: Ekleme)';
COMMENT ON PROCEDURE kategori_guncelle(text, integer, text) IS 'Kategori adını günceller (CRUD: Güncelleme)';
COMMENT ON PROCEDURE kategori_sil(text, integer) IS 'Kullanılmayan kategoriyi siler (CRUD: Silme)';
COMMENT ON PROCEDURE skin_ekle(text, text, integer, integer, text) IS 'Kataloğa skin ekler (CRUD: Ekleme)';
COMMENT ON PROCEDURE skin_guncelle(text, integer, text, integer, integer, text) IS 'Skin bilgilerini günceller (CRUD: Güncelleme)';
COMMENT ON PROCEDURE skin_sil(text, integer) IS 'Kullanılmayan skini siler (CRUD: Silme)';
COMMENT ON PROCEDURE kasa_ekle(text, text, text, numeric, text, boolean, integer[], integer[]) IS 'Kasa ve içeriğini tek transaction''da ekler (CRUD: Ekleme)';
COMMENT ON PROCEDURE kasa_guncelle(text, integer, text, text, numeric, text, boolean, integer[], integer[]) IS 'Kasa bilgilerini ve içerik ağırlıklarını günceller (CRUD: Güncelleme)';
COMMENT ON PROCEDURE kasa_sil(text, integer) IS 'Hiç açılmamış kasayı siler; açılmış kasa pasifleştirilmelidir (CRUD: Silme)';
COMMENT ON FUNCTION kasa_icerigini_yaz(integer, integer[], integer[]) IS 'Kasa içeriğini dizilerden yazar; ağırlığı 0 olan skini çıkarır';
COMMENT ON FUNCTION kasa_bilgisi_kontrol(text, numeric, text) IS 'Kasa adı, fiyatı ve renk kodunu doğrular';
COMMENT ON PROCEDURE kullanici_guncelle(text, text, text, text) IS 'Görünen adı ve rolü günceller; son yöneticinin rolü alınamaz (CRUD: Güncelleme)';
COMMENT ON PROCEDURE kullanici_durum_degistir(text, text, boolean) IS 'Hesabı pasifleştirir veya yeniden açar';
COMMENT ON PROCEDURE kullanici_sil(text, text) IS 'İşlem geçmişi olmayan kullanıcıyı siler (CRUD: Silme)';
COMMENT ON FUNCTION yonetici_sayisi(text) IS 'Verilen kullanıcı hariç aktif yönetici sayısı';
COMMENT ON VIEW v_kullanici_listesi IS 'Kullanıcılar, rolleri, bakiyeleri ve işlem geçmişi durumu (CRUD: Listeleme)';
COMMENT ON FUNCTION rapor_tarih_kontrol(date, date) IS 'Rapor tarih aralığını doğrular (en fazla 1 yıl)';
COMMENT ON FUNCTION rapor_gunluk_satislar(date, date) IS 'Rapor: seçilen aralıkta gün gün satış sayısı, hacim ve komisyon';
COMMENT ON FUNCTION rapor_kategori_satislari(date, date) IS 'Rapor: kategoriye göre satışlar ve hacimdeki payı';
COMMENT ON FUNCTION rapor_en_cok_satan_skinler(date, date, integer) IS 'Rapor: en çok satan skinler (rank pencere fonksiyonu)';
COMMENT ON FUNCTION rapor_kasa_performansi(date, date) IS 'Rapor: kasa başına açılış, gelir, oyuncu sayısı ve en nadir çıkan';
COMMENT ON FUNCTION rapor_kullanici_aktivitesi(date, date) IS 'Rapor: kullanıcı başına alım, satış, kasa açılışı ve bakiye akışı';
COMMENT ON PROCEDURE ilan_olustur(integer, text, numeric) IS 'İlan oluşturur; eşyanın sahibi ve eşya başına tek aktif ilan kuralı denetlenir';
COMMENT ON PROCEDURE ilan_yonet(integer, text, numeric) IS 'İlan fiyatını günceller; fiyat NULL verilirse ilanı kaldırır';
COMMENT ON PROCEDURE takas_gonder(integer, integer, text, text) IS 'Takas teklifi gönderir; aynı teklif iki kez bekleyemez';
COMMENT ON PROCEDURE takas_reddet(integer, text) IS 'Alıcının bekleyen teklifi reddetmesi';
COMMENT ON FUNCTION bakiye_hareketi_kaydet() IS 'Trigger fonksiyonu: bakiye değişimini neden ve kaynak bilgisiyle bakiye_hareketleri tablosuna yazar';
COMMENT ON FUNCTION cuzdan_ac() IS 'Trigger fonksiyonu: yeni kullanıcı için cüzdan açar';
COMMENT ON FUNCTION denetim_kaydi_yaz() IS 'Trigger fonksiyonu: satır değişikliklerini denetim_kaydi tablosuna JSONB olarak yazar';
COMMENT ON FUNCTION hareket_nedeni_ayarla(text, bigint, bigint) IS 'Bakiye hareketinin nedenini ve kaynağını transaction ayarına yazar';
COMMENT ON FUNCTION ilan_fiyati_kontrol(numeric) IS 'İlan fiyatının aralığını ve ondalık basamak sayısını doğrular';
COMMENT ON FUNCTION islem_yapani_ayarla(text) IS 'İşlemi yapan kullanıcıyı denetim kaydı için transaction ayarına yazar';
COMMENT ON FUNCTION takas_esyalari_kontrol(integer, integer, text, text) IS 'Takastaki iki eşyanın sahipliğini ve ilanda olmadığını kilitleyerek doğrular';
COMMENT ON FUNCTION yerel_bugun() IS 'İstanbul saatine göre bugünün tarihi';
