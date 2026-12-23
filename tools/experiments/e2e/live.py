#!/usr/bin/env python3
"""Thi nghiem tren he thong THAT (Docker). Chi can Python 3 va docker, khong can jq/curl.

    python tools/experiments/e2e/live.py up          # dung stack rieng `ats-exp` (cong 1xxxx), khong dung du lieu demo
    python tools/experiments/e2e/live.py idor        # TN-SEC1: phan quyen cheo (NFR-01)
    python tools/experiments/e2e/live.py hang        # cho OpenAI "treo" (blackhole)
    python tools/experiments/e2e/live.py kill        # TN-Q2: kill -9 Worker giua lo (NFR-08)
    python tools/experiments/e2e/live.py batch100    # TN-NET1: lo 100 CV khi OpenAI treo (NFR-07, MT2)
    python tools/experiments/e2e/live.py rank5000    # TN-DB1: danh sach xep hang 5.000 don (NFR-09)
    python tools/experiments/e2e/live.py down        # xoa stack rieng kem du lieu cua no
"""
import json
import os
import subprocess
import sys
import time
import urllib.error
import urllib.request

sys.stdout.reconfigure(encoding="utf-8", line_buffering=True)
PROJECT = "ats-exp"
API = "http://localhost:18080"
PASSWORD = "Demo@123"  # DatabaseSeeder.DemoPassword
ENV = {**os.environ, "API_PORT": "18080", "WEB_PORT": "18081", "DB_PORT": "15533", "REDIS_PORT": "16480",
       "MAILHOG_UI_PORT": "18025", "MAILHOG_SMTP_PORT": "11025", "AI_PROVIDER": "Fake", "OPENAI_API_KEY": "",
       "AI_BATCH_LIMIT_PER_DAY": "50"}
BASE = ["docker", "compose", "-p", PROJECT, "-f", "docker/docker-compose.yml"]
HANG = [*BASE, "-f", "tools/experiments/e2e/compose.hang-openai.yml"]
NOBODY = "00000000-0000-0000-0000-000000000001"


def sh(cmd, quiet=True):
    done = subprocess.run(cmd, env=ENV, capture_output=quiet, text=True, encoding="utf-8")
    if done.returncode != 0:
        sys.exit(f"LOI: {' '.join(cmd)}\n{done.stderr or ''}")
    return (done.stdout or "").strip()


def sql(query):
    return sh([*BASE, "exec", "-T", "db", "psql", "-U", "ats", "-d", "ats", "-v", "ON_ERROR_STOP=1", "-At", "-F", " | ", "-c", query])


def call(method, path, token=None, body=None):
    headers = {"Content-Type": "application/json"}
    if token:
        headers["Authorization"] = f"Bearer {token}"
    data = json.dumps(body).encode() if body is not None else None
    request = urllib.request.Request(API + path, data=data, method=method, headers=headers)
    try:
        with urllib.request.urlopen(request, timeout=120) as response:
            raw = response.read()
            status = response.status
    except urllib.error.HTTPError as error:
        raw, status = error.read(), error.code
    try:
        return status, json.loads(raw) if raw else None
    except ValueError:
        return status, None


def login(email):
    status, body = call("POST", "/api/auth/login", body={"email": email, "password": PASSWORD})
    assert status == 200, (email, status)
    return body["accessToken"]


def wait_healthy():
    for _ in range(90):
        try:
            if call("GET", "/health")[0] == 200:
                return
        except OSError:
            pass
        time.sleep(1)
    sys.exit("API khong len sau 90 giay")


def idor():
    hr1, hr2, c1, c2 = (login(f"{who}@ats.local") for who in ("hr1", "hr2", "ungvien1", "ungvien2"))
    app = sql("""SELECT a.id, a.job_id, a.cv_id FROM recruitment.applications a JOIN recruitment.jobs j ON j.id = a.job_id
                 JOIN identity.users h ON h.id = j.hr_owner_id JOIN recruitment.candidates c ON c.id = a.candidate_id
                 JOIN identity.users u ON u.id = c.user_id WHERE h.email = 'hr1@ats.local' AND u.email = 'ungvien1@ats.local' LIMIT 1""")
    app1, job1, cv1 = app.split(" | ")
    interview1 = sql("""SELECT i.id FROM recruitment.interviews i JOIN recruitment.applications a ON a.id = i.application_id
                        JOIN recruitment.jobs j ON j.id = a.job_id JOIN identity.users h ON h.id = j.hr_owner_id
                        WHERE h.email = 'hr1@ats.local' LIMIT 1""")
    status, batch = call("POST", "/api/screening-jobs", hr1, {"jobId": job1})
    screening = batch["id"] if status in (200, 201, 202) else sql(f"SELECT id FROM aiscreening.screening_jobs WHERE job_id = '{job1}' LIMIT 1")
    questions = {"questions": [{"category": "technical", "question": "x?", "source": "Manual"}]}
    note = {"status": "Screening", "note": "chiem quyen"}
    meeting = {"scheduledAt": "2027-06-01T09:00:00+07:00", "mode": "online", "locationOrLink": "https://x.test", "interviewerName": "X"}
    verdict = {"rating": 1, "comment": "x", "recommendation": "Reject"}
    probes = [("HR khac", hr2, *p) for p in [
        ("GET", f"/api/jobs/{job1}/applications", None), ("GET", f"/api/jobs/{job1}/scoring-log", None),
        ("GET", f"/api/jobs/{job1}/screening-jobs/latest", None), ("PATCH", f"/api/jobs/{job1}", {"title": "chiem"}),
        ("POST", f"/api/jobs/{job1}/close", None), ("POST", "/api/screening-jobs", {"jobId": job1}),
        ("GET", f"/api/screening-jobs/{screening}", None), ("GET", f"/api/applications/{app1}", None),
        ("GET", f"/api/applications/{app1}/cv-file", None), ("GET", f"/api/applications/{app1}/ai-score", None),
        ("PATCH", f"/api/applications/{app1}/status", note), ("POST", f"/api/applications/{app1}/questions", None),
        ("GET", f"/api/applications/{app1}/interviews", None), ("POST", f"/api/applications/{app1}/interviews", meeting),
        ("GET", f"/api/interviews/{interview1}/questions", None), ("PUT", f"/api/interviews/{interview1}/questions", questions),
        ("POST", f"/api/interviews/{interview1}/evaluations", verdict), ("POST", f"/api/interviews/{interview1}/resend-invite", None)]]
    probes += [("Ung vien khac", c2, *p) for p in [
        ("GET", f"/api/applications/{app1}", None), ("GET", f"/api/applications/{app1}/cv-file", None),
        ("GET", f"/api/applications/{app1}/ai-score", None), ("DELETE", f"/api/applications/{app1}/keep-consent", None),
        ("DELETE", f"/api/me/cvs/{cv1}", None), ("PATCH", f"/api/me/cvs/{cv1}/default", None),
        ("POST", "/api/ai/score-preview", {"cvId": cv1, "jobId": job1}), ("POST", "/api/applications", {"jobId": job1, "cvId": cv1}),
        ("GET", f"/api/jobs/{job1}/applications", None), ("GET", f"/api/jobs/{job1}/scoring-log", None),
        ("GET", "/api/reports/preview-outcomes", None), ("GET", "/api/reports/dashboard", None), ("GET", "/api/admin/users", None)]]
    probes += [("HR thuong", hr1, "GET", "/api/admin/users", None)]
    probes += [("Khong token", None, "GET", path, None) for path in (
        f"/api/jobs/{job1}/applications", f"/api/applications/{app1}", f"/api/applications/{app1}/cv-file",
        f"/api/jobs/{job1}/scoring-log", "/api/reports/preview-outcomes", "/api/me/cvs")]

    leaks = 0
    names = {job1: "{tin HR1}", app1: "{don UV1}", cv1: "{CV UV1}", interview1: "{phong van HR1}", screening: "{lo HR1}"}
    for who, token, method, path, body in probes:
        status, _ = call(method, path, token, body)
        ok = status in (401, 403, 404)
        leaks += not ok
        shown = path
        for key, name in names.items():
            shown = shown.replace(key, name)
        print(f"  {'dat ' if ok else 'LOT!'} {status}  {who:<14} {method:<6} {shown}")
    print("  -- doi chung: chu so huu phai vao duoc")
    for who, token, path in (("HR1", hr1, f"/api/jobs/{job1}/applications"), ("HR1", hr1, f"/api/jobs/{job1}/scoring-log"),
                             ("HR1", hr1, f"/api/applications/{app1}/cv-file"), ("Ung vien 1", c1, f"/api/applications/{app1}")):
        status, _ = call("GET", path, token)
        leaks += status != 200
        print(f"  {'dat ' if status == 200 else 'HONG'} {status}  {who:<14} GET    {path.replace(job1, '{tin HR1}').replace(app1, '{don UV1}')}")
    print(f"KET QUA: {len(probes)} phep thu cheo, {leaks} sai ky vong")
    sys.exit(1 if leaks else 0)


def new_job(count, owner, chars=8000):
    """Tin moi kem <count> ung vien, moi nguoi mot CV khac nhau, chua cham."""
    return sql(f"""
        WITH j AS (INSERT INTO recruitment.jobs (id, hr_owner_id, title, description, requirements, location, employment_type, status, posted_at, created_at)
                   SELECT gen_random_uuid(), id, 'TN {count} don', 'Xay dung API', 'C#, ASP.NET Core, PostgreSQL, Docker', 'Ha Noi', 'FullTime', 'Open', now(), now()
                   FROM identity.users WHERE email = '{owner}' RETURNING id),
             t AS MATERIALIZED (SELECT i, gen_random_uuid() u, gen_random_uuid() c, gen_random_uuid() v, gen_random_uuid() a FROM generate_series(1, {count}) i),
             x1 AS (INSERT INTO identity.users (id, email, password_hash, role, is_active, created_at, full_name)
                    SELECT u, 'tn-' || u || '@test.local', 'x', 'Candidate', TRUE, now(), 'TN ' || i FROM t),
             x2 AS (INSERT INTO recruitment.candidates (id, user_id, full_name, created_at) SELECT c, u, 'Ung vien TN ' || i, now() FROM t),
             x3 AS (INSERT INTO recruitment.cvs (id, candidate_id, name, file_path, file_type, file_size, extracted_text, is_default, uploaded_at)
                    SELECT v, c, 'CV ' || i, 'tn/khong-co-file', 'pdf', 1000,
                           'Lap trinh vien C#, Docker. ' || (i % 7) || ' nam kinh nghiem. ' || left(repeat(md5(i::text) || ' ', {chars // 33 + 1}), {chars}), TRUE, now() FROM t),
             x4 AS (INSERT INTO recruitment.applications (id, job_id, candidate_id, cv_id, status, applied_at, updated_at)
                    SELECT a, j.id, c, v, 'Applied', now(), now() FROM t, j)
        SELECT id FROM j""")


def follow(batch_id, limit, on_tick=None):
    start = time.time()
    last = None
    while time.time() - start < limit:
        row = sql(f"SELECT status, done_count, failed_count, target_count FROM aiscreening.screening_jobs WHERE id = '{batch_id}'")
        if row != last:
            print(f"  t={time.time() - start:5.0f}s  {row}")
            last = row
        if row.startswith("Done"):
            return time.time() - start
        if on_tick:
            on_tick(time.time() - start)
        time.sleep(5)
    sys.exit(f"KHONG xong sau {limit} giay: {last}")


def states(job):
    return sql(f"""SELECT coalesce(string_agg(k || '=' || n, ', '), 'khong co') FROM (
        SELECT coalesce(s.screening_status, 'chua co dong') || '/' || coalesce(s.adapter_used, '-') k, count(*) n
        FROM recruitment.applications a LEFT JOIN aiscreening.ai_scores s ON s.application_id = a.id WHERE a.job_id = '{job}' GROUP BY 1) q""")


def pending():
    redis = [*BASE, "exec", "-T", "queue", "redis-cli"]
    return f"stream={sh([*redis, 'XLEN', 'ats:aiscreening:stream'])} chua xac nhan={sh([*redis, 'XPENDING', 'ats:aiscreening:stream', 'workers']).split()[0]}"


def hang():
    sh([*HANG, "up", "-d", "api", "worker"])
    wait_healthy()
    print("OpenAI dang 'treo' cho api va worker")


def kill():
    job = new_job(20, "hr1@ats.local", 500)
    hr = login("hr1@ats.local")
    status, batch = call("POST", "/api/screening-jobs", hr, {"jobId": job})
    print(f"Lo 20 CV: HTTP {status}, {batch['targetCount']} viec. Cho 10 giay roi kill -9 Worker.")
    time.sleep(10)
    sh([*HANG, "kill", "worker"])
    print("  ngay sau khi kill:", pending(), "|", states(job))
    time.sleep(3)
    sh([*HANG, "start", "worker"])
    seconds = follow(batch["id"], 600)
    print(f"  ket thuc sau {seconds:.0f}s:", pending(), "|", states(job))
    lost = sql(f"SELECT count(*) FROM recruitment.applications a LEFT JOIN aiscreening.ai_scores s ON s.application_id = a.id "
               f"AND s.screening_status IN ('Scored', 'Failed') WHERE a.job_id = '{job}' AND s.id IS NULL")
    print(f"KET QUA: {lost} viec mat hoac ket o Processing (ky vong 0)")


def batch100():
    job = new_job(100, "hr2@ats.local", 3000)
    hr = login("hr2@ats.local")
    status, batch = call("POST", "/api/screening-jobs", hr, {"jobId": job})
    print(f"Lo 100 CV: HTTP {status}, OpenAI treo.")
    seconds = follow(batch["id"], 1800)
    print("  ", states(job))
    print(f"KET QUA: 100 CV trong {seconds / 60:.1f} phut (nguong MT2: 30 phut)")


def rank5000():
    job = new_job(5000, "hr3@ats.local", 8000)
    sql(f"""INSERT INTO aiscreening.ai_scores (id, application_id, score, summary, strengths, gaps, screening_status, adapter_used, is_human_reviewed, updated_at)
            SELECT gen_random_uuid(), id, (random() * 100)::int, 'tom tat', '[]', '[]', 'Scored', 'OpenAI', FALSE, now()
            FROM recruitment.applications WHERE job_id = '{job}'""")
    sql("VACUUM ANALYZE")
    hr = login("hr3@ats.local")
    path = f"/api/jobs/{job}/applications?page=1&pageSize=50"
    times = []
    for _ in range(30):
        start = time.perf_counter()
        status, body = call("GET", path, hr)
        times.append((time.perf_counter() - start) * 1000)
        assert status == 200 and body["total"] == 5000 and len(body["items"]) == 50
    times = sorted(times[5:])
    print(f"  HTTP tron goi (25 lan, bo 5 lan khoi dong): trung vi {times[12]:.1f} ms, p95 {times[23]:.1f} ms")
    for name, query in {
        "lay khoa xep hang don": f"SELECT id, status, applied_at FROM recruitment.applications WHERE job_id = '{job}'",
        "lay khoa diem": f"SELECT s.application_id, s.score, s.adapter_used, s.input_hash FROM aiscreening.ai_scores s "
                         f"WHERE s.application_id IN (SELECT id FROM recruitment.applications WHERE job_id = '{job}')",
        "lay 50 dong hien thi": f"SELECT a.id, c.full_name, v.name, a.status FROM recruitment.applications a JOIN recruitment.candidates c ON c.id = a.candidate_id "
                                f"JOIN recruitment.cvs v ON v.id = a.cv_id WHERE a.id IN (SELECT id FROM recruitment.applications WHERE job_id = '{job}' LIMIT 50)",
        "(cach cu) keo ca toan van CV": f"SELECT sum(length(v.extracted_text)) FROM recruitment.applications a JOIN recruitment.cvs v ON v.id = a.cv_id WHERE a.job_id = '{job}'"}.items():
        plan = sql(f"EXPLAIN ANALYZE {query}")
        print(f"  {name:<30} {[line for line in plan.splitlines() if 'Execution Time' in line][0].strip()}")


def up():
    sh([*BASE, "up", "-d", "--build"], quiet=False)
    wait_healthy()


def down():
    sh([*BASE, "down", "-v"], quiet=False)


if __name__ == "__main__":
    for step in sys.argv[1:]:
        print(f"\n== {step} ==")
        {f.__name__: f for f in (up, idor, hang, kill, batch100, rank5000, down)}[step]()
