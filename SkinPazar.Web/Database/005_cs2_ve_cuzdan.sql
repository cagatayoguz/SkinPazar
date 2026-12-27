ALTER TABLE skin_pazar.skinler ADD COLUMN external_id varchar(40) UNIQUE;
ALTER TABLE skin_pazar.skinler ADD COLUMN image_url text
    CHECK (image_url IS NULL OR image_url ~ '^https://community[.]akamai[.]steamstatic[.]com/economy/image/[A-Za-z0-9_-]+$');
ALTER TABLE skin_pazar.skinler ADD COLUMN weapon_type varchar(60);
ALTER TABLE skin_pazar.demo_verisi DROP CONSTRAINT demo_verisi_id_check;
ALTER TABLE skin_pazar.demo_verisi ADD CONSTRAINT demo_verisi_id_check CHECK (id IN (1, 2, 3));
INSERT INTO skin_pazar.nadirlikler (name,color,sort_order) VALUES ('Kaçak','#e4ae39',8)
ON CONFLICT DO NOTHING;

CREATE PROCEDURE skin_pazar.skin_cs2_kaydet(p_actor text, p_id integer, p_name text,
    p_category integer, p_rarity integer, p_art text, p_image text, p_weapon text)
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    IF p_id = 0 THEN
        CALL skin_ekle(p_actor, p_name, p_category, p_rarity, p_art);
        UPDATE skinler SET image_url = p_image, weapon_type = nullif(btrim(p_weapon), '')
        WHERE lower(name) = lower(btrim(p_name));
    ELSE
        CALL skin_guncelle(p_actor, p_id, p_name, p_category, p_rarity, p_art);
        UPDATE skinler SET image_url = p_image, weapon_type = nullif(btrim(p_weapon), '') WHERE id = p_id;
    END IF;
END;
$$;

CREATE TABLE skin_pazar.top_up_packages (
    amount integer PRIMARY KEY CHECK (amount > 0)
);
INSERT INTO skin_pazar.top_up_packages (amount) VALUES (250), (500), (1000), (2500);

CREATE TABLE skin_pazar.demo_cards (
    code varchar(16) PRIMARY KEY,
    name varchar(40) NOT NULL,
    last_four char(4) NOT NULL CHECK (last_four ~ '^[0-9]{4}$')
);
INSERT INTO skin_pazar.demo_cards (code, name, last_four)
VALUES ('debit', 'Demo banka kartı', '0412'), ('credit', 'Demo kredi kartı', '0786');

CREATE TABLE skin_pazar.wallet_top_ups (
    request_id uuid PRIMARY KEY,
    user_id text NOT NULL REFERENCES skin_pazar.cuzdanlar ON DELETE RESTRICT,
    amount integer NOT NULL REFERENCES skin_pazar.top_up_packages ON DELETE RESTRICT,
    card_code varchar(16) NOT NULL REFERENCES skin_pazar.demo_cards ON DELETE RESTRICT,
    created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ON skin_pazar.wallet_top_ups (user_id, created_at DESC);

CREATE PROCEDURE skin_pazar.top_up_wallet(p_request uuid, p_user text, p_amount integer, p_card text)
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM top_up_packages WHERE amount = p_amount)
        OR NOT EXISTS (SELECT 1 FROM demo_cards WHERE code = p_card) THEN
        RAISE EXCEPTION 'top_up_invalid_selection';
    END IF;

    INSERT INTO wallet_top_ups (request_id, user_id, amount, card_code)
    VALUES (p_request, p_user, p_amount, p_card)
    ON CONFLICT (request_id) DO NOTHING;

    IF NOT FOUND THEN
        IF NOT EXISTS (SELECT 1 FROM wallet_top_ups WHERE request_id = p_request
            AND user_id = p_user AND amount = p_amount AND card_code = p_card) THEN
            RAISE EXCEPTION 'top_up_request_conflict';
        END IF;
        RETURN;
    END IF;

    PERFORM hareket_nedeni_ayarla('deposit', NULL, NULL);
    UPDATE cuzdanlar SET balance = balance + p_amount
    WHERE user_id = p_user AND balance <= 99999999999999.99 - p_amount;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'top_up_balance_limit';
    END IF;
END;
$$;
