-- =====================================================================
-- 003 · Türkçe tablo adları
-- ---------------------------------------------------------------------
-- Tablolar silinip yeniden yaratılmaz: ALTER TABLE ... RENAME TO ile
-- yeniden adlandırılır, böylece tüm veriler, kimlikler ve ilişkiler korunur.
-- Kısıt, indeks, sekans ve trigger adları da yeni tablo adına uyarlanır.
-- View'lar tabloya OID ile bağlı olduğu için kendiliğinden güncellenir;
-- procedure ve fonksiyon gövdeleri ise metin olarak saklandığından yeni
-- adlarla yeniden oluşturulur.
-- (schema_versions -> sema_surumleri adlandırması uygulama tarafından,
--  migration'lar başlamadan önce yapılır.)
-- =====================================================================
SET LOCAL search_path TO skin_pazar, pg_catalog;

-- ---------------------------------------------------------------------
-- 1. Tablolar
-- ---------------------------------------------------------------------
ALTER TABLE "AspNetUsers"      RENAME TO kullanicilar;
ALTER TABLE "AspNetRoles"      RENAME TO roller;
ALTER TABLE "AspNetUserRoles"  RENAME TO kullanici_rolleri;
ALTER TABLE "AspNetUserClaims" RENAME TO kullanici_talepleri;
ALTER TABLE "AspNetRoleClaims" RENAME TO rol_talepleri;
ALTER TABLE "AspNetUserLogins" RENAME TO kullanici_girisleri;
ALTER TABLE "AspNetUserTokens" RENAME TO kullanici_belirtecleri;
ALTER TABLE categories         RENAME TO kategoriler;
ALTER TABLE rarities           RENAME TO nadirlikler;
ALTER TABLE skins              RENAME TO skinler;
ALTER TABLE wear_conditions    RENAME TO asinma_durumlari;
ALTER TABLE wallets            RENAME TO cuzdanlar;
ALTER TABLE balance_movements  RENAME TO bakiye_hareketleri;
ALTER TABLE inventory_items    RENAME TO envanter_esyalari;
ALTER TABLE listings           RENAME TO ilanlar;
ALTER TABLE market_settings    RENAME TO pazar_ayarlari;
ALTER TABLE sales              RENAME TO satislar;
ALTER TABLE trade_offers       RENAME TO takas_teklifleri;
ALTER TABLE case_contents      RENAME TO kasa_icerikleri;
ALTER TABLE case_openings      RENAME TO kasa_acilislari;
ALTER TABLE cases              RENAME TO kasalar;
ALTER TABLE daily_rewards      RENAME TO gunluk_oduller;
ALTER TABLE favorites          RENAME TO favoriler;
ALTER TABLE audit_log          RENAME TO denetim_kaydi;
ALTER TABLE demo_seed          RENAME TO demo_verisi;

-- ---------------------------------------------------------------------
-- 2. Kısıtlar (PRIMARY KEY / UNIQUE / EXCLUDE kısıtının indeksi de birlikte adlanır)
-- ---------------------------------------------------------------------
ALTER TABLE rol_talepleri RENAME CONSTRAINT "AspNetRoleClaims_RoleId_fkey" TO rol_talepleri_roleid_fkey;
ALTER TABLE rol_talepleri RENAME CONSTRAINT "AspNetRoleClaims_pkey" TO rol_talepleri_pkey;
ALTER TABLE roller RENAME CONSTRAINT "AspNetRoles_pkey" TO roller_pkey;
ALTER TABLE kullanici_talepleri RENAME CONSTRAINT "AspNetUserClaims_UserId_fkey" TO kullanici_talepleri_userid_fkey;
ALTER TABLE kullanici_talepleri RENAME CONSTRAINT "AspNetUserClaims_pkey" TO kullanici_talepleri_pkey;
ALTER TABLE kullanici_girisleri RENAME CONSTRAINT "AspNetUserLogins_UserId_fkey" TO kullanici_girisleri_userid_fkey;
ALTER TABLE kullanici_girisleri RENAME CONSTRAINT "AspNetUserLogins_pkey" TO kullanici_girisleri_pkey;
ALTER TABLE kullanici_rolleri RENAME CONSTRAINT "AspNetUserRoles_RoleId_fkey" TO kullanici_rolleri_roleid_fkey;
ALTER TABLE kullanici_rolleri RENAME CONSTRAINT "AspNetUserRoles_UserId_fkey" TO kullanici_rolleri_userid_fkey;
ALTER TABLE kullanici_rolleri RENAME CONSTRAINT "AspNetUserRoles_pkey" TO kullanici_rolleri_pkey;
ALTER TABLE kullanici_belirtecleri RENAME CONSTRAINT "AspNetUserTokens_UserId_fkey" TO kullanici_belirtecleri_userid_fkey;
ALTER TABLE kullanici_belirtecleri RENAME CONSTRAINT "AspNetUserTokens_pkey" TO kullanici_belirtecleri_pkey;
ALTER TABLE kullanicilar RENAME CONSTRAINT "AspNetUsers_pkey" TO kullanicilar_pkey;
ALTER TABLE denetim_kaydi RENAME CONSTRAINT audit_log_actor_id_fkey TO denetim_kaydi_actor_id_fkey;
ALTER TABLE denetim_kaydi RENAME CONSTRAINT audit_log_check TO denetim_kaydi_check;
ALTER TABLE denetim_kaydi RENAME CONSTRAINT audit_log_operation_check TO denetim_kaydi_operation_check;
ALTER TABLE denetim_kaydi RENAME CONSTRAINT audit_log_pkey TO denetim_kaydi_pkey;
ALTER TABLE bakiye_hareketleri RENAME CONSTRAINT balance_movements_balance_after_check TO bakiye_hareketleri_balance_after_check;
ALTER TABLE bakiye_hareketleri RENAME CONSTRAINT balance_movements_case_opening_id_fkey TO bakiye_hareketleri_case_opening_id_fkey;
ALTER TABLE bakiye_hareketleri RENAME CONSTRAINT balance_movements_case_reason TO bakiye_hareketleri_case_reason;
ALTER TABLE bakiye_hareketleri RENAME CONSTRAINT balance_movements_delta_check TO bakiye_hareketleri_delta_check;
ALTER TABLE bakiye_hareketleri RENAME CONSTRAINT balance_movements_one_source TO bakiye_hareketleri_one_source;
ALTER TABLE bakiye_hareketleri RENAME CONSTRAINT balance_movements_pkey TO bakiye_hareketleri_pkey;
ALTER TABLE bakiye_hareketleri RENAME CONSTRAINT balance_movements_reason_check TO bakiye_hareketleri_reason_check;
ALTER TABLE bakiye_hareketleri RENAME CONSTRAINT balance_movements_sale_id_fkey TO bakiye_hareketleri_sale_id_fkey;
ALTER TABLE bakiye_hareketleri RENAME CONSTRAINT balance_movements_sale_reason TO bakiye_hareketleri_sale_reason;
ALTER TABLE bakiye_hareketleri RENAME CONSTRAINT balance_movements_user_id_fkey TO bakiye_hareketleri_user_id_fkey;
ALTER TABLE kasa_icerikleri RENAME CONSTRAINT case_contents_case_id_fkey TO kasa_icerikleri_case_id_fkey;
ALTER TABLE kasa_icerikleri RENAME CONSTRAINT case_contents_pkey TO kasa_icerikleri_pkey;
ALTER TABLE kasa_icerikleri RENAME CONSTRAINT case_contents_skin_id_fkey TO kasa_icerikleri_skin_id_fkey;
ALTER TABLE kasa_icerikleri RENAME CONSTRAINT case_contents_weight_check TO kasa_icerikleri_weight_check;
ALTER TABLE kasa_acilislari RENAME CONSTRAINT case_openings_case_id_fkey TO kasa_acilislari_case_id_fkey;
ALTER TABLE kasa_acilislari RENAME CONSTRAINT case_openings_item_id_fkey TO kasa_acilislari_item_id_fkey;
ALTER TABLE kasa_acilislari RENAME CONSTRAINT case_openings_item_id_key TO kasa_acilislari_item_id_key;
ALTER TABLE kasa_acilislari RENAME CONSTRAINT case_openings_pkey TO kasa_acilislari_pkey;
ALTER TABLE kasa_acilislari RENAME CONSTRAINT case_openings_price_paid_check TO kasa_acilislari_price_paid_check;
ALTER TABLE kasa_acilislari RENAME CONSTRAINT case_openings_user_id_fkey TO kasa_acilislari_user_id_fkey;
ALTER TABLE kasalar RENAME CONSTRAINT cases_color_check TO kasalar_color_check;
ALTER TABLE kasalar RENAME CONSTRAINT cases_name_check TO kasalar_name_check;
ALTER TABLE kasalar RENAME CONSTRAINT cases_pkey TO kasalar_pkey;
ALTER TABLE kasalar RENAME CONSTRAINT cases_price_check TO kasalar_price_check;
ALTER TABLE kategoriler RENAME CONSTRAINT categories_name_check TO kategoriler_name_check;
ALTER TABLE kategoriler RENAME CONSTRAINT categories_pkey TO kategoriler_pkey;
ALTER TABLE gunluk_oduller RENAME CONSTRAINT daily_rewards_amount_check TO gunluk_oduller_amount_check;
ALTER TABLE gunluk_oduller RENAME CONSTRAINT daily_rewards_pkey TO gunluk_oduller_pkey;
ALTER TABLE gunluk_oduller RENAME CONSTRAINT daily_rewards_streak_check TO gunluk_oduller_streak_check;
ALTER TABLE gunluk_oduller RENAME CONSTRAINT daily_rewards_user_id_fkey TO gunluk_oduller_user_id_fkey;
ALTER TABLE demo_verisi RENAME CONSTRAINT demo_seed_id_check TO demo_verisi_id_check;
ALTER TABLE demo_verisi RENAME CONSTRAINT demo_seed_pkey TO demo_verisi_pkey;
ALTER TABLE favoriler RENAME CONSTRAINT favorites_pkey TO favoriler_pkey;
ALTER TABLE favoriler RENAME CONSTRAINT favorites_skin_id_fkey TO favoriler_skin_id_fkey;
ALTER TABLE favoriler RENAME CONSTRAINT favorites_user_id_fkey TO favoriler_user_id_fkey;
ALTER TABLE envanter_esyalari RENAME CONSTRAINT inventory_items_owner_id_fkey TO envanter_esyalari_owner_id_fkey;
ALTER TABLE envanter_esyalari RENAME CONSTRAINT inventory_items_pkey TO envanter_esyalari_pkey;
ALTER TABLE envanter_esyalari RENAME CONSTRAINT inventory_items_skin_id_fkey TO envanter_esyalari_skin_id_fkey;
ALTER TABLE envanter_esyalari RENAME CONSTRAINT inventory_items_wear_check TO envanter_esyalari_wear_check;
ALTER TABLE ilanlar RENAME CONSTRAINT listings_check TO ilanlar_check;
ALTER TABLE ilanlar RENAME CONSTRAINT listings_item_id_fkey TO ilanlar_item_id_fkey;
ALTER TABLE ilanlar RENAME CONSTRAINT listings_pkey TO ilanlar_pkey;
ALTER TABLE ilanlar RENAME CONSTRAINT listings_price_check TO ilanlar_price_check;
ALTER TABLE ilanlar RENAME CONSTRAINT listings_seller_id_fkey TO ilanlar_seller_id_fkey;
ALTER TABLE ilanlar RENAME CONSTRAINT listings_status_check TO ilanlar_status_check;
ALTER TABLE pazar_ayarlari RENAME CONSTRAINT market_settings_commission_rate_check TO pazar_ayarlari_commission_rate_check;
ALTER TABLE pazar_ayarlari RENAME CONSTRAINT market_settings_daily_reward_check TO pazar_ayarlari_daily_reward_check;
ALTER TABLE pazar_ayarlari RENAME CONSTRAINT market_settings_id_check TO pazar_ayarlari_id_check;
ALTER TABLE pazar_ayarlari RENAME CONSTRAINT market_settings_pkey TO pazar_ayarlari_pkey;
ALTER TABLE pazar_ayarlari RENAME CONSTRAINT market_settings_streak_bonus_check TO pazar_ayarlari_streak_bonus_check;
ALTER TABLE nadirlikler RENAME CONSTRAINT rarities_color_check TO nadirlikler_color_check;
ALTER TABLE nadirlikler RENAME CONSTRAINT rarities_name_check TO nadirlikler_name_check;
ALTER TABLE nadirlikler RENAME CONSTRAINT rarities_pkey TO nadirlikler_pkey;
ALTER TABLE nadirlikler RENAME CONSTRAINT rarities_sort_order_check TO nadirlikler_sort_order_check;
ALTER TABLE nadirlikler RENAME CONSTRAINT rarities_sort_order_key TO nadirlikler_sort_order_key;
ALTER TABLE satislar RENAME CONSTRAINT sales_buyer_id_fkey TO satislar_buyer_id_fkey;
ALTER TABLE satislar RENAME CONSTRAINT sales_commission_check TO satislar_commission_check;
ALTER TABLE satislar RENAME CONSTRAINT sales_listing_id_fkey TO satislar_listing_id_fkey;
ALTER TABLE satislar RENAME CONSTRAINT sales_listing_id_key TO satislar_listing_id_key;
ALTER TABLE satislar RENAME CONSTRAINT sales_pkey TO satislar_pkey;
ALTER TABLE skinler RENAME CONSTRAINT skins_category_id_fkey TO skinler_category_id_fkey;
ALTER TABLE skinler RENAME CONSTRAINT skins_image_key_check TO skinler_image_key_check;
ALTER TABLE skinler RENAME CONSTRAINT skins_name_check TO skinler_name_check;
ALTER TABLE skinler RENAME CONSTRAINT skins_pkey TO skinler_pkey;
ALTER TABLE skinler RENAME CONSTRAINT skins_rarity_id_fkey TO skinler_rarity_id_fkey;
ALTER TABLE takas_teklifleri RENAME CONSTRAINT trade_offers_check TO takas_teklifleri_check;
ALTER TABLE takas_teklifleri RENAME CONSTRAINT trade_offers_check1 TO takas_teklifleri_check1;
ALTER TABLE takas_teklifleri RENAME CONSTRAINT trade_offers_check2 TO takas_teklifleri_check2;
ALTER TABLE takas_teklifleri RENAME CONSTRAINT trade_offers_offered_item_id_fkey TO takas_teklifleri_offered_item_id_fkey;
ALTER TABLE takas_teklifleri RENAME CONSTRAINT trade_offers_pkey TO takas_teklifleri_pkey;
ALTER TABLE takas_teklifleri RENAME CONSTRAINT trade_offers_recipient_id_fkey TO takas_teklifleri_recipient_id_fkey;
ALTER TABLE takas_teklifleri RENAME CONSTRAINT trade_offers_requested_item_id_fkey TO takas_teklifleri_requested_item_id_fkey;
ALTER TABLE takas_teklifleri RENAME CONSTRAINT trade_offers_sender_id_fkey TO takas_teklifleri_sender_id_fkey;
ALTER TABLE takas_teklifleri RENAME CONSTRAINT trade_offers_status_check TO takas_teklifleri_status_check;
ALTER TABLE cuzdanlar RENAME CONSTRAINT wallets_balance_check TO cuzdanlar_balance_check;
ALTER TABLE cuzdanlar RENAME CONSTRAINT wallets_pkey TO cuzdanlar_pkey;
ALTER TABLE cuzdanlar RENAME CONSTRAINT wallets_user_id_fkey TO cuzdanlar_user_id_fkey;
ALTER TABLE asinma_durumlari RENAME CONSTRAINT wear_conditions_check TO asinma_durumlari_check;
ALTER TABLE asinma_durumlari RENAME CONSTRAINT wear_conditions_max_wear_check TO asinma_durumlari_max_wear_check;
ALTER TABLE asinma_durumlari RENAME CONSTRAINT wear_conditions_min_wear_check TO asinma_durumlari_min_wear_check;
ALTER TABLE asinma_durumlari RENAME CONSTRAINT wear_conditions_name_key TO asinma_durumlari_name_key;
ALTER TABLE asinma_durumlari RENAME CONSTRAINT wear_conditions_no_overlap TO asinma_durumlari_no_overlap;
ALTER TABLE asinma_durumlari RENAME CONSTRAINT wear_conditions_pkey TO asinma_durumlari_pkey;

-- ---------------------------------------------------------------------
-- 3. İndeksler
-- ---------------------------------------------------------------------
ALTER INDEX "AspNetRoleClaims_RoleId_idx" RENAME TO rol_talepleri_roleid_idx;
ALTER INDEX "AspNetUserClaims_UserId_idx" RENAME TO kullanici_talepleri_userid_idx;
ALTER INDEX "AspNetUserLogins_UserId_idx" RENAME TO kullanici_girisleri_userid_idx;
ALTER INDEX "AspNetUserRoles_RoleId_idx" RENAME TO kullanici_rolleri_roleid_idx;
ALTER INDEX audit_log_changed_at_idx RENAME TO denetim_kaydi_changed_at_idx;
ALTER INDEX audit_log_table_name_row_key_idx RENAME TO denetim_kaydi_table_name_row_key_idx;
ALTER INDEX balance_movements_case_opening_id_idx RENAME TO bakiye_hareketleri_case_opening_id_idx;
ALTER INDEX balance_movements_sale_id_idx RENAME TO bakiye_hareketleri_sale_id_idx;
ALTER INDEX balance_movements_user_id_created_at_idx RENAME TO bakiye_hareketleri_user_id_created_at_idx;
ALTER INDEX case_contents_skin_id_idx RENAME TO kasa_icerikleri_skin_id_idx;
ALTER INDEX case_openings_case_id_idx RENAME TO kasa_acilislari_case_id_idx;
ALTER INDEX case_openings_user_id_created_at_idx RENAME TO kasa_acilislari_user_id_created_at_idx;
ALTER INDEX cases_unique_name RENAME TO kasalar_unique_name;
ALTER INDEX categories_unique_name RENAME TO kategoriler_unique_name;
ALTER INDEX favorites_skin_id_idx RENAME TO favoriler_skin_id_idx;
ALTER INDEX inventory_items_owner_id_idx RENAME TO envanter_esyalari_owner_id_idx;
ALTER INDEX inventory_items_skin_id_idx RENAME TO envanter_esyalari_skin_id_idx;
ALTER INDEX listings_item_id_idx RENAME TO ilanlar_item_id_idx;
ALTER INDEX listings_one_active_item RENAME TO ilanlar_one_active_item;
ALTER INDEX listings_price_idx RENAME TO ilanlar_price_idx;
ALTER INDEX rarities_unique_name RENAME TO nadirlikler_unique_name;
ALTER INDEX sales_buyer_id_created_at_idx RENAME TO satislar_buyer_id_created_at_idx;
ALTER INDEX skins_category_id_idx RENAME TO skinler_category_id_idx;
ALTER INDEX skins_rarity_id_idx RENAME TO skinler_rarity_id_idx;
ALTER INDEX skins_unique_name RENAME TO skinler_unique_name;
ALTER INDEX trade_offers_recipient_id_created_at_idx RENAME TO takas_teklifleri_recipient_id_created_at_idx;
ALTER INDEX trade_offers_sender_id_created_at_idx RENAME TO takas_teklifleri_sender_id_created_at_idx;
ALTER INDEX trades_one_pending_pair RENAME TO takas_teklifleri_tek_bekleyen_teklif;

-- ---------------------------------------------------------------------
-- 4. Kimlik (identity) sekansları
-- ---------------------------------------------------------------------
ALTER SEQUENCE "AspNetRoleClaims_Id_seq" RENAME TO rol_talepleri_id_seq;
ALTER SEQUENCE "AspNetUserClaims_Id_seq" RENAME TO kullanici_talepleri_id_seq;
ALTER SEQUENCE audit_log_id_seq RENAME TO denetim_kaydi_id_seq;
ALTER SEQUENCE balance_movements_id_seq RENAME TO bakiye_hareketleri_id_seq;
ALTER SEQUENCE case_openings_id_seq RENAME TO kasa_acilislari_id_seq;
ALTER SEQUENCE cases_id_seq RENAME TO kasalar_id_seq;
ALTER SEQUENCE categories_id_seq RENAME TO kategoriler_id_seq;
ALTER SEQUENCE inventory_items_id_seq RENAME TO envanter_esyalari_id_seq;
ALTER SEQUENCE listings_id_seq RENAME TO ilanlar_id_seq;
ALTER SEQUENCE rarities_id_seq RENAME TO nadirlikler_id_seq;
ALTER SEQUENCE sales_id_seq RENAME TO satislar_id_seq;
ALTER SEQUENCE skins_id_seq RENAME TO skinler_id_seq;
ALTER SEQUENCE trade_offers_id_seq RENAME TO takas_teklifleri_id_seq;

-- ---------------------------------------------------------------------
-- 5. Trigger'lar
-- ---------------------------------------------------------------------
ALTER TRIGGER users_open_wallet ON kullanicilar RENAME TO kullanicilar_cuzdan_ac;
ALTER TRIGGER case_contents_audit ON kasa_icerikleri RENAME TO kasa_icerikleri_denetim;
ALTER TRIGGER cases_audit ON kasalar RENAME TO kasalar_denetim;
ALTER TRIGGER categories_audit ON kategoriler RENAME TO kategoriler_denetim;
ALTER TRIGGER inventory_expire_trades ON envanter_esyalari RENAME TO envanter_takaslari_gecersiz_kil;
ALTER TRIGGER listings_audit ON ilanlar RENAME TO ilanlar_denetim;
ALTER TRIGGER market_settings_audit ON pazar_ayarlari RENAME TO pazar_ayarlari_denetim;
ALTER TRIGGER skins_audit ON skinler RENAME TO skinler_denetim;
ALTER TRIGGER trade_offers_audit ON takas_teklifleri RENAME TO takas_teklifleri_denetim;
ALTER TRIGGER wallets_log_balance ON cuzdanlar RENAME TO cuzdanlar_bakiye_kaydi;

-- ---------------------------------------------------------------------
-- 6. Denetim kaydındaki eski tablo adları
-- ---------------------------------------------------------------------
UPDATE denetim_kaydi AS d SET table_name = m.yeni
FROM (VALUES
    ('AspNetUsers', 'kullanicilar'),
    ('AspNetRoles', 'roller'),
    ('AspNetUserRoles', 'kullanici_rolleri'),
    ('AspNetUserClaims', 'kullanici_talepleri'),
    ('AspNetRoleClaims', 'rol_talepleri'),
    ('AspNetUserLogins', 'kullanici_girisleri'),
    ('AspNetUserTokens', 'kullanici_belirtecleri'),
    ('categories', 'kategoriler'),
    ('rarities', 'nadirlikler'),
    ('skins', 'skinler'),
    ('wear_conditions', 'asinma_durumlari'),
    ('wallets', 'cuzdanlar'),
    ('balance_movements', 'bakiye_hareketleri'),
    ('inventory_items', 'envanter_esyalari'),
    ('listings', 'ilanlar'),
    ('market_settings', 'pazar_ayarlari'),
    ('sales', 'satislar'),
    ('trade_offers', 'takas_teklifleri'),
    ('case_contents', 'kasa_icerikleri'),
    ('case_openings', 'kasa_acilislari'),
    ('cases', 'kasalar'),
    ('daily_rewards', 'gunluk_oduller'),
    ('favorites', 'favoriler'),
    ('audit_log', 'denetim_kaydi'),
    ('demo_seed', 'demo_verisi')
) AS m (eski, yeni)
WHERE d.table_name = m.eski;

-- ---------------------------------------------------------------------
-- 7. Tablo adı geçen procedure ve fonksiyonlar yeni adlarla yeniden oluşturulur
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE skin_pazar.accept_trade(IN p_trade integer, IN p_recipient text)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
DECLARE
    v_trade takas_teklifleri%ROWTYPE;
BEGIN
    PERFORM set_actor(p_recipient);
    SELECT * INTO v_trade FROM takas_teklifleri
    WHERE id = p_trade AND recipient_id = p_recipient AND status = 'pending' FOR NO KEY UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'trade_unavailable';
    END IF;

    PERFORM check_trade_items(v_trade.offered_item_id, v_trade.requested_item_id, v_trade.sender_id, v_trade.recipient_id);
    UPDATE takas_teklifleri SET status = 'accepted', resolved_at = now() WHERE id = p_trade;
    UPDATE envanter_esyalari SET owner_id = v_trade.recipient_id WHERE id = v_trade.offered_item_id;
    UPDATE envanter_esyalari SET owner_id = v_trade.sender_id WHERE id = v_trade.requested_item_id;
END;
$procedure$;

CREATE OR REPLACE PROCEDURE skin_pazar.buy_listing(IN p_listing integer, IN p_buyer text, IN p_expected_price numeric)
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
    PERFORM set_actor(p_buyer);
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

    PERFORM set_movement('purchase', v_sale, NULL);
    UPDATE cuzdanlar SET balance = balance - v_listing.price WHERE user_id = p_buyer;
    PERFORM set_movement('sale', v_sale, NULL);
    UPDATE cuzdanlar SET balance = balance + v_listing.price - v_commission WHERE user_id = v_listing.seller_id;
    PERFORM set_movement(NULL, NULL, NULL);

    UPDATE envanter_esyalari SET owner_id = p_buyer WHERE id = v_item;
    UPDATE ilanlar SET status = 'sold', closed_at = now() WHERE id = p_listing;
END;
$procedure$;

CREATE OR REPLACE PROCEDURE skin_pazar.cancel_trade(IN p_trade integer, IN p_sender text)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
BEGIN
    PERFORM set_actor(p_sender);
    UPDATE takas_teklifleri SET status = 'cancelled', resolved_at = now()
    WHERE id = p_trade AND sender_id = p_sender AND status = 'pending';
    IF NOT FOUND THEN
        RAISE EXCEPTION 'trade_unavailable';
    END IF;
END;
$procedure$;

CREATE OR REPLACE PROCEDURE skin_pazar.create_listing(IN p_item integer, IN p_seller text, IN p_price numeric)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
BEGIN
    PERFORM set_actor(p_seller);
    PERFORM check_listing_price(p_price);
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

CREATE OR REPLACE PROCEDURE skin_pazar.manage_listing(IN p_listing integer, IN p_seller text, IN p_price numeric)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
DECLARE
    v_item integer;
BEGIN
    PERFORM set_actor(p_seller);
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
        PERFORM check_listing_price(p_price);
        UPDATE ilanlar SET price = p_price WHERE id = p_listing AND status = 'active';
    END IF;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'listing_unavailable';
    END IF;
END;
$procedure$;

CREATE OR REPLACE PROCEDURE skin_pazar.reject_trade(IN p_trade integer, IN p_recipient text)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
BEGIN
    PERFORM set_actor(p_recipient);
    UPDATE takas_teklifleri SET status = 'rejected', resolved_at = now()
    WHERE id = p_trade AND recipient_id = p_recipient AND status = 'pending';
    IF NOT FOUND THEN
        RAISE EXCEPTION 'trade_unavailable';
    END IF;
END;
$procedure$;

CREATE OR REPLACE PROCEDURE skin_pazar.send_trade(IN p_offered integer, IN p_requested integer, IN p_sender text, IN p_recipient text)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
BEGIN
    PERFORM set_actor(p_sender);
    PERFORM check_trade_items(p_offered, p_requested, p_sender, p_recipient);
    INSERT INTO takas_teklifleri (sender_id, recipient_id, offered_item_id, requested_item_id)
    VALUES (p_sender, p_recipient, p_offered, p_requested)
    ON CONFLICT (sender_id, recipient_id, offered_item_id, requested_item_id)
        WHERE status = 'pending' DO NOTHING;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'trade_duplicate';
    END IF;
END;
$procedure$;

CREATE OR REPLACE PROCEDURE skin_pazar.update_market_settings(IN p_actor text, IN p_rate numeric, IN p_reward numeric, IN p_bonus numeric)
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $procedure$
BEGIN
    PERFORM set_actor(p_actor);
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

CREATE OR REPLACE FUNCTION skin_pazar.audit_row()
 RETURNS trigger
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $function$
DECLARE
    v_old jsonb;
    v_new jsonb;
    v_actor text := nullif(current_setting('skin_pazar.actor_id', true), '');
BEGIN
    IF TG_OP IN ('UPDATE', 'DELETE') THEN
        v_old := to_jsonb(OLD);
    END IF;
    IF TG_OP IN ('INSERT', 'UPDATE') THEN
        v_new := to_jsonb(NEW);
    END IF;
    IF TG_OP = 'UPDATE' AND v_old = v_new THEN
        RETURN NULL;
    END IF;
    IF v_actor IS NOT NULL AND NOT EXISTS (SELECT 1 FROM kullanicilar WHERE "Id" = v_actor) THEN
        v_actor := NULL;
    END IF;

    INSERT INTO denetim_kaydi (table_name, operation, row_key, actor_id, old_data, new_data)
    VALUES (TG_TABLE_NAME, TG_OP,
            coalesce(v_new ->> 'id', v_old ->> 'id',
                     concat_ws('/', coalesce(v_new, v_old) ->> 'case_id', coalesce(v_new, v_old) ->> 'skin_id')),
            v_actor, v_old, v_new);
    RETURN NULL;
END;
$function$;

CREATE OR REPLACE FUNCTION skin_pazar.check_trade_items(p_offered integer, p_requested integer, p_sender text, p_recipient text)
 RETURNS void
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $function$
BEGIN
    IF p_sender = p_recipient OR p_offered = p_requested THEN
        RAISE EXCEPTION 'invalid_trade';
    END IF;
    PERFORM id FROM envanter_esyalari WHERE id IN (p_offered, p_requested) ORDER BY id FOR NO KEY UPDATE;
    IF NOT EXISTS (SELECT 1 FROM envanter_esyalari WHERE id = p_offered AND owner_id = p_sender)
        OR NOT EXISTS (SELECT 1 FROM envanter_esyalari WHERE id = p_requested AND owner_id = p_recipient) THEN
        RAISE EXCEPTION 'trade_ownership_changed';
    END IF;
    IF EXISTS (SELECT 1 FROM ilanlar WHERE item_id IN (p_offered, p_requested) AND status = 'active') THEN
        RAISE EXCEPTION 'item_listed';
    END IF;
END;
$function$;

CREATE OR REPLACE FUNCTION skin_pazar.claim_daily_reward(p_user text)
 RETURNS numeric
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $function$
DECLARE
    v_streak integer;
    v_amount numeric(12,2);
BEGIN
    PERFORM set_actor(p_user);
    -- Aynı kullanıcının eşzamanlı isteklerini cüzdan kilidiyle sırala.
    PERFORM 1 FROM cuzdanlar WHERE user_id = p_user FOR NO KEY UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'reward_unavailable';
    END IF;
    IF EXISTS (SELECT 1 FROM gunluk_oduller WHERE user_id = p_user AND reward_date = local_today()) THEN
        RAISE EXCEPTION 'reward_claimed';
    END IF;

    v_streak := reward_streak(p_user) + 1;
    SELECT daily_reward + streak_bonus * least(v_streak - 1, 6) INTO STRICT v_amount
    FROM pazar_ayarlari WHERE id = 1;

    INSERT INTO gunluk_oduller (user_id, reward_date, amount, streak)
    VALUES (p_user, local_today(), v_amount, v_streak);
    PERFORM set_movement('daily_reward', NULL, NULL);
    UPDATE cuzdanlar SET balance = balance + v_amount WHERE user_id = p_user;
    RETURN v_amount;
END;
$function$;

CREATE OR REPLACE FUNCTION skin_pazar.expire_stale_trades()
 RETURNS trigger
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $function$
BEGIN
    UPDATE takas_teklifleri SET status = 'expired', resolved_at = now()
    WHERE status = 'pending' AND (offered_item_id = NEW.id OR requested_item_id = NEW.id);
    RETURN NEW;
END;
$function$;

CREATE OR REPLACE FUNCTION skin_pazar.log_balance()
 RETURNS trigger
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $function$
BEGIN
    IF NEW.balance <> OLD.balance THEN
        INSERT INTO bakiye_hareketleri (user_id, delta, balance_after, reason, sale_id, case_opening_id)
        VALUES (NEW.user_id, NEW.balance - OLD.balance, NEW.balance,
                coalesce(nullif(current_setting('skin_pazar.reason', true), ''), 'other'),
                nullif(current_setting('skin_pazar.sale_id', true), '')::bigint,
                nullif(current_setting('skin_pazar.case_opening_id', true), '')::bigint);
    END IF;
    RETURN NEW;
END;
$function$;

CREATE OR REPLACE FUNCTION skin_pazar.open_case(p_case integer, p_user text)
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
    PERFORM set_actor(p_user);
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

    PERFORM set_movement('case_open', NULL, v_opening);
    UPDATE cuzdanlar SET balance = balance - v_case.price WHERE user_id = p_user;
    PERFORM set_movement(NULL, NULL, NULL);
    RETURN v_opening;
END;
$function$;

CREATE OR REPLACE FUNCTION skin_pazar.open_wallet()
 RETURNS trigger
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $function$
BEGIN
    INSERT INTO cuzdanlar (user_id) VALUES (NEW."Id");
    RETURN NEW;
END;
$function$;

CREATE OR REPLACE FUNCTION skin_pazar.reward_streak(p_user text)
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
                     WHERE last_day >= local_today() - 1
                     ORDER BY last_day DESC LIMIT 1), 0)
$function$;

CREATE OR REPLACE FUNCTION skin_pazar.toggle_favorite(p_user text, p_skin integer)
 RETURNS boolean
 LANGUAGE plpgsql
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $function$
BEGIN
    DELETE FROM favoriler WHERE user_id = p_user AND skin_id = p_skin;
    IF FOUND THEN
        RETURN false;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM skinler WHERE id = p_skin) THEN
        RAISE EXCEPTION 'skin_unavailable';
    END IF;
    INSERT INTO favoriler (user_id, skin_id) VALUES (p_user, p_skin) ON CONFLICT DO NOTHING;
    RETURN true;
END;
$function$;

CREATE OR REPLACE FUNCTION skin_pazar.wear_condition_of(p_wear numeric)
 RETURNS character
 LANGUAGE sql
 STABLE
 SET search_path TO 'pg_catalog', 'skin_pazar'
AS $function$
    SELECT code FROM asinma_durumlari
    WHERE p_wear >= min_wear AND (p_wear < max_wear OR (max_wear = 1 AND p_wear = 1))
$function$;

-- 8. Görünen açıklama
COMMENT ON TABLE sema_surumleri IS 'Uygulanan şema sürümleri (migration)';
