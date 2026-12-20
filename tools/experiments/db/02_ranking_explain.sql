-- TN-DB1: tai lai DUNG 3 truy van ma ApplicationService.ListForJobAsync sinh ra (EF Core):
--   (1) applications WHERE job_id = @job ORDER BY applied_at        (ListByJobAsync)
--   (2) cvs WHERE id = ANY(@ids)  -- EF lay CA entity Cv, gom extracted_text
--   (3) ban thu: chi lay cot can (id, name) -- de so sanh
\set job '''11111111-1111-1111-1111-111111111111'''
\timing on
\echo '== (1) Ho so cua 1 tin =='
EXPLAIN (ANALYZE, BUFFERS, COSTS OFF)
SELECT * FROM recruitment.applications WHERE job_id = :job::uuid ORDER BY applied_at;

CREATE TEMP TABLE ids AS SELECT cv_id FROM recruitment.applications WHERE job_id = :job::uuid;
\echo '== (2) Nhu code hien tai: lay ca entity Cv (co extracted_text) =='
EXPLAIN (ANALYZE, BUFFERS, COSTS OFF)
SELECT * FROM recruitment.cvs WHERE id = ANY (ARRAY(SELECT cv_id FROM ids));
SELECT pg_size_pretty(sum(octet_length(extracted_text))::bigint) AS du_lieu_cv_keo_ve
FROM recruitment.cvs WHERE id = ANY (ARRAY(SELECT cv_id FROM ids));
\echo '== (3) Chi lay cot can (id, name) =='
EXPLAIN (ANALYZE, BUFFERS, COSTS OFF)
SELECT id, name FROM recruitment.cvs WHERE id = ANY (ARRAY(SELECT cv_id FROM ids));
