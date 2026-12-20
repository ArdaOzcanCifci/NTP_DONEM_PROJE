-- ============================================================
-- Egitim / Kurs Yonetim Sistemi - PostgreSQL sema + ornek veri
-- ============================================================
-- Calistirma (kendi terminalinizde):
--   1) CREATE DATABASE kurs_yonetim;          (bir kez, postgres veritabanina bagliyken)
--   2) psql -U postgres -d kurs_yonetim -f database/kurs_yonetim.sql
--
-- DIKKAT: Bu script tablolari yeniden olusturur; mevcut veriler silinir.

-- Dosya UTF-8'dir; Windows'ta psql varsayilan kodlamasi Turkce karakterleri bozmasin.
SET client_encoding TO 'UTF8';

DROP TABLE IF EXISTS kayitlar CASCADE;
DROP TABLE IF EXISTS kurslar CASCADE;
DROP TABLE IF EXISTS ogrenciler CASCADE;
DROP TABLE IF EXISTS egitmenler CASCADE;

CREATE TABLE egitmenler (
    id           serial PRIMARY KEY,
    ad           varchar(50)  NOT NULL,
    soyad        varchar(50)  NOT NULL,
    email        varchar(100) NOT NULL,
    telefon      varchar(20)  NOT NULL DEFAULT '',
    kayit_tarihi timestamp    NOT NULL DEFAULT now(),
    brans        varchar(60)  NOT NULL DEFAULT '',
    biyografi    text         NOT NULL DEFAULT ''
);

CREATE TABLE ogrenciler (
    id           serial PRIMARY KEY,
    ad           varchar(50)  NOT NULL,
    soyad        varchar(50)  NOT NULL,
    email        varchar(100) NOT NULL,
    telefon      varchar(20)  NOT NULL DEFAULT '',
    kayit_tarihi timestamp    NOT NULL DEFAULT now(),
    dogum_tarihi timestamp    NOT NULL,
    sehir        varchar(40)  NOT NULL DEFAULT ''
);

CREATE TABLE kurslar (
    id              serial PRIMARY KEY,
    ad              varchar(100)  NOT NULL,
    aciklama        text          NOT NULL DEFAULT '',
    kategori        integer       NOT NULL,          -- 0 Yazilim, 1 Tasarim, 2 Isletme, 3 YabanciDil, 4 KisiselGelisim
    ucret           numeric(10,2) NOT NULL DEFAULT 0,
    kontenjan       integer       NOT NULL CHECK (kontenjan > 0),
    baslangic_tarihi timestamp    NOT NULL,
    bitis_tarihi     timestamp    NOT NULL,
    aktif           boolean       NOT NULL DEFAULT true,
    egitmen_id      integer       NOT NULL REFERENCES egitmenler(id) ON DELETE RESTRICT,
    CHECK (bitis_tarihi > baslangic_tarihi),
    CHECK (ucret >= 0)
);

CREATE TABLE kayitlar (
    id           serial PRIMARY KEY,
    ogrenci_id   integer   NOT NULL REFERENCES ogrenciler(id) ON DELETE RESTRICT,
    kurs_id      integer   NOT NULL REFERENCES kurslar(id) ON DELETE RESTRICT,
    kayit_tarihi timestamp NOT NULL DEFAULT now(),
    durum        integer   NOT NULL DEFAULT 0,       -- 0 Aktif, 1 Tamamlandi, 2 Iptal
    puan         integer   CHECK (puan BETWEEN 0 AND 100),
    UNIQUE (ogrenci_id, kurs_id)
);

-- ---------------- Ornek veriler ----------------

INSERT INTO egitmenler (ad, soyad, email, telefon, brans, biyografi) VALUES
('Ayşe',   'Yılmaz', 'ayse.yilmaz@kursmerkezi.com',  '0532 111 22 33', 'Yazılım',        '10 yıllık C# ve .NET eğitmeni.'),
('Mehmet', 'Kaya',   'mehmet.kaya@kursmerkezi.com',  '0533 222 33 44', 'Tasarım',        'UI/UX tasarım uzmanı, eski ajans sanat yönetmeni.'),
('Zeynep', 'Demir',  'zeynep.demir@kursmerkezi.com', '0534 333 44 55', 'Yabancı Dil',    'CELTA sertifikalı İngilizce öğretmeni.');

INSERT INTO ogrenciler (ad, soyad, email, telefon, dogum_tarihi, sehir) VALUES
('Ali',    'Çelik',  'ali.celik@mail.com',   '0541 111 11 11', '2004-03-15', 'İstanbul'),
('Elif',   'Şahin',  'elif.sahin@mail.com',  '0542 222 22 22', '2003-07-22', 'Ankara'),
('Burak',  'Öztürk', 'burak.ozturk@mail.com','0543 333 33 33', '2005-01-10', 'İzmir'),
('Selin',  'Arslan', 'selin.arslan@mail.com','0544 444 44 44', '2002-11-05', 'Bursa'),
('Can',    'Aydın',  'can.aydin@mail.com',   '0545 555 55 55', '2004-09-30', 'İstanbul');

INSERT INTO kurslar (ad, aciklama, kategori, ucret, kontenjan, baslangic_tarihi, bitis_tarihi, aktif, egitmen_id) VALUES
('C# ile Nesne Tabanlı Programlama', 'Sınıflar, kalıtım, arayüzler ve katmanlı mimari temelleri.', 0, 4500, 20, '2026-12-07', '2027-01-15', true, 1),
('SQL ve Veritabanı Tasarımı',       'ER tasarımı, normalizasyon ve sorgu yazma uygulamaları.',    0, 3800, 25, '2026-12-14', '2027-01-25', true, 1),
('UI/UX Tasarıma Giriş',             'Figma ile arayüz tasarımı ve kullanılabilirlik ilkeleri.',   1, 3200, 15, '2027-01-05', '2027-02-10', true, 2),
('İngilizce B1 Konuşma Kulübü',      'Haftada iki gün konuşma pratiği ve kelime çalışması.',       3, 2500, 12, '2026-12-01', '2027-02-01', true, 3),
('Proje Yönetimi Temelleri',         'Agile, Scrum ve planlama araçlarıyla proje yönetimi.',       2, 2900, 18, '2027-01-12', '2027-02-16', true, 2),
('Etkili İletişim ve Sunum',         'Topluluk önünde konuşma ve sunum hazırlama teknikleri.',     4, 1800, 10, '2026-11-20', '2026-12-20', false, 3);

INSERT INTO kayitlar (ogrenci_id, kurs_id, kayit_tarihi, durum, puan) VALUES
(1, 1, '2026-11-20', 0, NULL),
(1, 2, '2026-11-21', 0, NULL),
(2, 3, '2026-11-22', 0, NULL),
(2, 4, '2026-11-22', 0, NULL),
(3, 1, '2026-11-23', 0, NULL),
(4, 4, '2026-10-01', 1, 85),
(4, 5, '2026-11-24', 0, NULL),
(5, 2, '2026-11-25', 0, NULL),
(5, 6, '2026-11-01', 2, NULL);