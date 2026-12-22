-- Tını Müzik Stüdyosu örnek verisi: 3 oda, 5 eğitmen, 7 ders türü, 11 üye,
-- bu hafta ve gelecek hafta (Pazartesi-Cumartesi) her gün 7 oturum, oturum kayıtları ve aidatlar.
-- Yalnızca sentetik örnek veri. SQL Editor'da yönetici olarak, 01_schema.sql sonrası çalıştırın.
-- Tekrar çalıştırmak mevcut kayıtları güncellemez/silmez (ON CONFLICT DO NOTHING).
BEGIN;
INSERT INTO studio.rooms (id, name) VALUES (1, 'Piyano Odası'), (2, 'Davul Odası'), (3, 'Prova Salonu') ON CONFLICT DO NOTHING;
INSERT INTO studio.trainers (id, name, hourly_fee) VALUES
    (1, 'Aslı', 700), (2, 'Mert', 650), (3, 'Kaan', 650), (4, 'İrem', 750), (5, 'Deniz', 600) ON CONFLICT DO NOTHING;
INSERT INTO studio.lesson_types (id, name) VALUES
    (1, 'Piyano'), (2, 'Klasik Gitar'), (3, 'Davul'), (4, 'Şan'),
    (5, 'Bağlama'), (6, 'Elektro Gitar'), (7, 'Grup Provası') ON CONFLICT DO NOTHING;
INSERT INTO studio.members (id, name, monthly_fee) VALUES
    (1, 'Ada Yıldız', 2000), (2, 'Can Demir', 1800), (3, 'Ela Kaya', 2000), (4, 'Mina Aksoy', 2200),
    (5, 'Ali Şahin', 1800), (6, 'Ege Arslan', 2000), (7, 'Su Çelik', 2200), (8, 'Arda Koç', 1800),
    (9, 'Nil Öztürk', 2000), (10, 'Kerem Aydın', 1800), (11, 'Selin Polat', 2200) ON CONFLICT DO NOTHING;
INSERT INTO studio.enrollments (member_id, lesson_type_id)
    SELECT id, (id - 1) % 7 + 1 FROM generate_series(1, 11) AS id ON CONFLICT DO NOTHING;

-- Günlük plan: saat, ders, oda, eğitmen. Pazar kapalı.
WITH week AS (
    SELECT date_trunc('week', CURRENT_TIMESTAMP AT TIME ZONE 'Europe/Istanbul')::date AS monday
), plan(slot, start_time, lesson_type_id, room_id, trainer_id) AS (VALUES
    (1, TIME '10:00', 1, 1, 1), (2, TIME '11:30', 2, 3, 2), (3, TIME '14:00', 3, 2, 3), (4, TIME '15:30', 4, 1, 4),
    (5, TIME '17:00', 5, 3, 5), (6, TIME '18:30', 6, 2, 2), (7, TIME '20:00', 7, 3, 3)
), days AS (
    SELECT d, row_number() OVER (ORDER BY d) - 1 AS n FROM generate_series(0, 12) AS d WHERE d <> 6
)
INSERT INTO studio.sessions (id, session_date, start_time, lesson_type_id, room_id, trainer_id)
SELECT days.n * 7 + plan.slot, week.monday + days.d, plan.start_time, plan.lesson_type_id, plan.room_id, plan.trainer_id
FROM week CROSS JOIN days CROSS JOIN plan
ON CONFLICT DO NOTHING;

-- Her oturuma 2-3 üye kayıtlı.
INSERT INTO studio.bookings (session_id, member_id)
SELECT s.id, m.id FROM studio.sessions s CROSS JOIN studio.members m
WHERE (m.id + s.id) % 4 = 0 AND m.id <= 11 AND s.id <= 84
ON CONFLICT DO NOTHING;

-- Geçen ay herkes ödedi. Bu ay ilk yedi üye ödedi (üçü bu hafta), diğer dördü bekliyor.
WITH today AS (
    SELECT (CURRENT_TIMESTAMP AT TIME ZONE 'Europe/Istanbul')::date AS d
), month AS (
    SELECT date_trunc('month', d)::date AS this_month, d,
           date_trunc('week', d)::date AS monday FROM today
)
INSERT INTO studio.membership_dues (member_id, period, amount, is_paid, paid_on)
SELECT m.id, to_char(month.this_month - INTERVAL '1 month', 'YYYY-MM'), m.monthly_fee, true,
       (month.this_month - INTERVAL '1 month')::date + (m.id % 10) + 1
FROM studio.members m CROSS JOIN month WHERE m.id <= 11
UNION ALL
SELECT m.id, to_char(month.this_month, 'YYYY-MM'), m.monthly_fee, m.id <= 7,
       CASE WHEN m.id <= 3 THEN month.monday
            WHEN m.id <= 7 THEN greatest(month.this_month, month.d - m.id)
       END
FROM studio.members m CROSS JOIN month WHERE m.id <= 11
ON CONFLICT DO NOTHING;

-- Açık kimliklerle seed sonrası yeni kayıtların kimlikleri çakışmaz; tekrar çalıştırma sequence'i geriye almaz.
SELECT setval('studio.rooms_id_seq', greatest((SELECT max(id) FROM studio.rooms), (SELECT last_value FROM studio.rooms_id_seq)));
SELECT setval('studio.trainers_id_seq', greatest((SELECT max(id) FROM studio.trainers), (SELECT last_value FROM studio.trainers_id_seq)));
SELECT setval('studio.lesson_types_id_seq', greatest((SELECT max(id) FROM studio.lesson_types), (SELECT last_value FROM studio.lesson_types_id_seq)));
SELECT setval('studio.sessions_id_seq', greatest((SELECT max(id) FROM studio.sessions), (SELECT last_value FROM studio.sessions_id_seq)));
SELECT setval('studio.members_id_seq', greatest((SELECT max(id) FROM studio.members), (SELECT last_value FROM studio.members_id_seq)));
COMMIT;
