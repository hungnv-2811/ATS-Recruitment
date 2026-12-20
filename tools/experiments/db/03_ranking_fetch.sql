-- TN-DB1 (tiep): EXPLAIN ANALYZE KHONG giai nen/keo cot TOAST ve client, nen thoi gian tren
-- danh gia thap chi phi that. O day keo THAT du lieu ve client (bo output) va do thoi gian.
\set job '''11111111-1111-1111-1111-111111111111'''
CREATE TEMP TABLE ids AS SELECT cv_id FROM recruitment.applications WHERE job_id = :job::uuid;
\timing on
\o /dev/null
-- lam nong cache 1 lan
SELECT * FROM recruitment.cvs WHERE id = ANY (ARRAY(SELECT cv_id FROM ids));
\o
\echo '-- (A) entity day du x3 (nhu EF hien tai)'
\o /dev/null
SELECT * FROM recruitment.cvs WHERE id = ANY (ARRAY(SELECT cv_id FROM ids));
SELECT * FROM recruitment.cvs WHERE id = ANY (ARRAY(SELECT cv_id FROM ids));
SELECT * FROM recruitment.cvs WHERE id = ANY (ARRAY(SELECT cv_id FROM ids));
\o
\echo '-- (B) chi (id, name) x3 (projection)'
\o /dev/null
SELECT id, name FROM recruitment.cvs WHERE id = ANY (ARRAY(SELECT cv_id FROM ids));
SELECT id, name FROM recruitment.cvs WHERE id = ANY (ARRAY(SELECT cv_id FROM ids));
SELECT id, name FROM recruitment.cvs WHERE id = ANY (ARRAY(SELECT cv_id FROM ids));
\o
