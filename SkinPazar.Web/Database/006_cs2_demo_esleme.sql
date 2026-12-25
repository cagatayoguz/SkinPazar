ALTER TABLE skin_pazar.demo_verisi DROP CONSTRAINT demo_verisi_id_check;
ALTER TABLE skin_pazar.demo_verisi ADD CONSTRAINT demo_verisi_id_check CHECK (id IN (1, 2, 3, 4));

CREATE TABLE skin_pazar.cs2_demo_eslemeleri (
    eski_skin_id integer PRIMARY KEY,
    yeni_skin_id integer NOT NULL REFERENCES skin_pazar.skinler ON DELETE CASCADE,
    eski_kayit jsonb NOT NULL
);

CREATE PROCEDURE skin_pazar.cs2_demo_skinlerini_tasi()
LANGUAGE plpgsql SET search_path = pg_catalog, skin_pazar AS $$
BEGIN
    LOCK TABLE skinler, envanter_esyalari, kasa_icerikleri, favoriler IN SHARE ROW EXCLUSIVE MODE;
    WITH eski AS (
        SELECT s.id, s.category_id, to_jsonb(s) AS kayit,
               row_number() OVER (PARTITION BY s.category_id ORDER BY s.id) AS sira
        FROM skinler s
        WHERE s.external_id IS NULL AND s.image_url IS NULL
          AND (s.name IN ('Nebula', 'Gece Yarası', 'Derin Akıntı', 'Kızıl Kıvılcım', 'Zümrüt Pençe', 'Pembe Frekans')
               OR s.image_key ~ '^(rifle|knife|pistol|glove|smg|heavy)-[0-9]{2}$')
    ), yeni AS (
        SELECT id, category_id, row_number() OVER (PARTITION BY category_id ORDER BY id) AS sira,
               count(*) OVER (PARTITION BY category_id) AS adet
        FROM skinler WHERE external_id IS NOT NULL AND image_url IS NOT NULL
    )
    INSERT INTO cs2_demo_eslemeleri (eski_skin_id, yeni_skin_id, eski_kayit)
    SELECT e.id, y.id, e.kayit
    FROM eski e JOIN yeni y ON y.category_id = e.category_id AND y.sira = 1 + (e.sira - 1) % y.adet;

    IF EXISTS (
        SELECT 1 FROM skinler s
        WHERE s.external_id IS NULL AND s.image_url IS NULL
          AND (s.name IN ('Nebula', 'Gece Yarası', 'Derin Akıntı', 'Kızıl Kıvılcım', 'Zümrüt Pençe', 'Pembe Frekans')
               OR s.image_key ~ '^(rifle|knife|pistol|glove|smg|heavy)-[0-9]{2}$')
          AND NOT EXISTS (SELECT 1 FROM cs2_demo_eslemeleri e WHERE e.eski_skin_id = s.id)
    ) THEN
        RAISE EXCEPTION 'Eski demo skini için aynı kategoride CS2 karşılığı bulunamadı.';
    END IF;

    UPDATE envanter_esyalari i SET skin_id = e.yeni_skin_id
    FROM cs2_demo_eslemeleri e WHERE i.skin_id = e.eski_skin_id;

    INSERT INTO kasa_icerikleri (case_id, skin_id, weight)
    SELECT k.case_id, e.yeni_skin_id, sum(k.weight)::integer
    FROM kasa_icerikleri k JOIN cs2_demo_eslemeleri e ON e.eski_skin_id = k.skin_id
    GROUP BY k.case_id, e.yeni_skin_id
    ON CONFLICT (case_id, skin_id) DO UPDATE SET weight = kasa_icerikleri.weight + excluded.weight;
    DELETE FROM kasa_icerikleri k USING cs2_demo_eslemeleri e WHERE k.skin_id = e.eski_skin_id;

    INSERT INTO favoriler (user_id, skin_id, created_at)
    SELECT f.user_id, e.yeni_skin_id, min(f.created_at)
    FROM favoriler f JOIN cs2_demo_eslemeleri e ON e.eski_skin_id = f.skin_id
    GROUP BY f.user_id, e.yeni_skin_id
    ON CONFLICT (user_id, skin_id) DO UPDATE SET created_at = least(favoriler.created_at, excluded.created_at);

    DELETE FROM skinler s USING cs2_demo_eslemeleri e WHERE s.id = e.eski_skin_id;
END;
$$;
