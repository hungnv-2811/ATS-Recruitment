-- Seed: :n ho so vao MOT tin (job co dinh) + :noise ho so ra tin khac; moi CV ~ :cvkb KB chu.
-- Dung: psql -v n=5000 -v noise=50000 -v cvkb=8 -f 01_seed.sql
\set job '''11111111-1111-1111-1111-111111111111'''
TRUNCATE recruitment.candidates, recruitment.cvs, recruitment.applications, aiscreening.ai_scores;

INSERT INTO recruitment.candidates
SELECT gen_random_uuid(), gen_random_uuid(), 'Ung vien ' || g, NULL, NULL, now()
FROM generate_series(1, :n + :noise) g;

INSERT INTO recruitment.cvs
SELECT gen_random_uuid(), c.id, 'CV ' || c.full_name, 'cv/' || c.id || '.pdf', 'pdf', 200000,
       -- Chu kho nen (md5 ngau nhien) de giong CV that: van ban lap lai bi TOAST nen ~20 lan, sai so do.
       (SELECT string_agg(md5(random()::text || g::text || c.id::text), ' ') FROM generate_series(1, (:cvkb * 1024) / 33) g),
       true, now()
FROM recruitment.candidates c;

WITH numbered AS (
  SELECT c.id AS candidate_id, v.id AS cv_id, row_number() OVER () AS rn
  FROM recruitment.candidates c JOIN recruitment.cvs v ON v.candidate_id = c.id)
INSERT INTO recruitment.applications
SELECT gen_random_uuid(),
       CASE WHEN rn <= :n THEN :job::uuid ELSE gen_random_uuid() END,
       candidate_id, cv_id, 'Applied', NULL, now() - (rn || ' seconds')::interval, now()
FROM numbered;

INSERT INTO aiscreening.ai_scores
SELECT gen_random_uuid(), a.id, (random()*100)::int, 'Tom tat', '["C#"]', '["Docker"]',
       'Scored', 'OpenAI', 'gpt-4o-mini', NULL, NULL, false, now(), now()
FROM recruitment.applications a;

ANALYZE;
SELECT 'ho so trong tin' AS k, count(*) FROM recruitment.applications WHERE job_id = :job::uuid
UNION ALL SELECT 'tong ho so', count(*) FROM recruitment.applications
UNION ALL SELECT 'dung luong cvs (MB)', pg_total_relation_size('recruitment.cvs')/1024/1024;
