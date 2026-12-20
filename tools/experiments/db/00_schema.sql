-- Tap con schema THAT cua SmartATS: cot, kieu, chi muc lay nguyen tu
-- src/Shared/ATS.Persistence/Migrations/20261116055018_AddModuleTables.cs
-- (chi cac bang can cho thi nghiem; bo FK xuyen schema de seed nhanh).
DROP SCHEMA IF EXISTS recruitment CASCADE;
DROP SCHEMA IF EXISTS aiscreening CASCADE;
CREATE SCHEMA recruitment;
CREATE SCHEMA aiscreening;

CREATE TABLE recruitment.candidates (
  id uuid PRIMARY KEY, user_id uuid NOT NULL, full_name varchar(200) NOT NULL,
  phone varchar(30), address varchar(500), created_at timestamptz NOT NULL);
CREATE UNIQUE INDEX ix_candidates_user_id ON recruitment.candidates(user_id);

CREATE TABLE recruitment.cvs (
  id uuid PRIMARY KEY, candidate_id uuid NOT NULL, name varchar(200) NOT NULL,
  file_path varchar(500) NOT NULL, file_type varchar(10) NOT NULL, file_size int NOT NULL,
  extracted_text text NOT NULL, is_default boolean NOT NULL, uploaded_at timestamptz NOT NULL);
CREATE INDEX ix_cvs_candidate_id ON recruitment.cvs(candidate_id);
CREATE UNIQUE INDEX ix_cvs_default ON recruitment.cvs(candidate_id) WHERE is_default;

CREATE TABLE recruitment.applications (
  id uuid PRIMARY KEY, job_id uuid NOT NULL, candidate_id uuid NOT NULL, cv_id uuid NOT NULL,
  status varchar(20) NOT NULL, hr_note varchar(4000),
  applied_at timestamptz NOT NULL, updated_at timestamptz NOT NULL);
CREATE INDEX ix_applications_candidate_id ON recruitment.applications(candidate_id);
CREATE INDEX ix_applications_cv_id ON recruitment.applications(cv_id);
CREATE UNIQUE INDEX ix_applications_job_id_candidate_id ON recruitment.applications(job_id, candidate_id);
CREATE INDEX ix_applications_job_id_status ON recruitment.applications(job_id, status);

CREATE TABLE aiscreening.ai_scores (
  id uuid PRIMARY KEY, application_id uuid NOT NULL, score int, summary text,
  strengths text NOT NULL, gaps text NOT NULL, screening_status varchar(20) NOT NULL,
  adapter_used varchar(20), model_version varchar(100), cache_id uuid,
  failure_reason varchar(500), is_human_reviewed boolean NOT NULL,
  scored_at timestamptz, updated_at timestamptz NOT NULL);
CREATE UNIQUE INDEX ix_ai_scores_application_id ON aiscreening.ai_scores(application_id);

CREATE TABLE aiscreening.ai_usage_quotas (
  id uuid PRIMARY KEY, user_id uuid NOT NULL, usage_date date NOT NULL,
  preview_count int NOT NULL, batch_count int NOT NULL, updated_at timestamptz NOT NULL);
CREATE UNIQUE INDEX ix_ai_usage_quotas_user_id_usage_date ON aiscreening.ai_usage_quotas(user_id, usage_date);
