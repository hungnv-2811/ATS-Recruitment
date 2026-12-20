"""TN-DB2: 200 request "Xem truoc diem" dong thoi cua CUNG 1 ung vien, han muc 20/ngay.
So sanh 2 cach:
  (A) DOC-SUA-GHI (cach "tu nhien" sinh vien hay viet / cach EF InMemory trong test):
      SELECT count -> neu < limit thi UPDATE count+1   (2 lenh rieng, khong khoa)
  (B) Cach THAT cua repo (EfAiUsageQuota.cs): 1 lenh nguyen tu
      INSERT ... ON CONFLICT (user_id, usage_date) DO UPDATE SET c = c + 1 WHERE c < @limit RETURNING c
Du doan: (A) cho qua > 20 (race condition, lost update); (B) cho qua DUNG 20.
Chay: pip install psycopg2-binary ; python3 04_quota_race.py [so_request=200] [limit=20]
Can: max_connections >= so_request + 10 (Postgres mac dinh 100 -> dung 80 request, hoac tang max_connections).
"""
import os, sys, uuid, threading, datetime, psycopg2

# Mac dinh: Postgres cua docker compose (cong 5432, user ats). Doi bang bien PG_DSN neu khac.
DSN = os.environ.get("PG_DSN", "host=localhost port=5432 dbname=ats_exp user=ats password=Dev_Password123!")
N = int(sys.argv[1]) if len(sys.argv) > 1 else 200
LIMIT = int(sys.argv[2]) if len(sys.argv) > 2 else 20
TODAY = datetime.date.today()

ATOMIC = """
INSERT INTO aiscreening.ai_usage_quotas (id, user_id, usage_date, preview_count, batch_count, updated_at)
VALUES (%(id)s, %(uid)s, %(d)s, 1, 0, now())
ON CONFLICT (user_id, usage_date) DO UPDATE
   SET preview_count = ai_usage_quotas.preview_count + 1, updated_at = EXCLUDED.updated_at
 WHERE ai_usage_quotas.preview_count < %(limit)s
RETURNING preview_count;"""

if os.environ.get("SABOTAGE"):
    # Kiem chung NGUOC: bo menh de WHERE -> (B) phai thanh SAI. Neu van "DUNG" thi thi nghiem vo dung.
    ATOMIC = ATOMIC.replace(" WHERE ai_usage_quotas.preview_count < %(limit)s\n", "\n")

def naive(conn, uid):
    with conn.cursor() as c:
        c.execute("SELECT preview_count FROM aiscreening.ai_usage_quotas WHERE user_id=%s AND usage_date=%s", (uid, TODAY))
        row = c.fetchone()
        count = row[0] if row else 0
        if count >= LIMIT:
            return False
        c.execute("UPDATE aiscreening.ai_usage_quotas SET preview_count=%s, updated_at=now() WHERE user_id=%s AND usage_date=%s",
                  (count + 1, uid, TODAY))
        return True

def atomic(conn, uid):
    with conn.cursor() as c:
        c.execute(ATOMIC, {"id": str(uuid.uuid4()), "uid": uid, "d": TODAY, "limit": LIMIT})
        return c.fetchone() is not None

def run(name, fn, preseed):
    uid = str(uuid.uuid4())
    if preseed:  # cach (A) can co san dong; tao dong count=0 truoc
        with psycopg2.connect(DSN) as conn, conn.cursor() as c:
            c.execute("INSERT INTO aiscreening.ai_usage_quotas VALUES (%s,%s,%s,0,0,now())", (str(uuid.uuid4()), uid, TODAY))
    conns = [psycopg2.connect(DSN) for _ in range(N)]
    for c in conns: c.autocommit = True
    barrier = threading.Barrier(N)
    ok = []
    lock = threading.Lock()
    def worker(i):
        barrier.wait()            # tha tat ca cung luc
        r = fn(conns[i], uid)
        with lock: ok.append(r)
    ts = [threading.Thread(target=worker, args=(i,)) for i in range(N)]
    [t.start() for t in ts]; [t.join() for t in ts]
    with conns[0].cursor() as c:
        c.execute("SELECT preview_count FROM aiscreening.ai_usage_quotas WHERE user_id=%s", (uid,))
        final = c.fetchone()[0]
    [c.close() for c in conns]
    allowed = sum(ok)
    verdict = "DUNG" if allowed == LIMIT and final == LIMIT else "SAI"
    print(f"{name:<26} cho qua={allowed:>4}  dem_trong_DB={final:>4}  (ky vong {LIMIT})  => {verdict}")
    return allowed, final

if __name__ == "__main__":
    print(f"{N} request dong thoi, han muc {LIMIT}")
    for i in range(1, 4):
        print(f"-- lan {i}")
        run("(A) doc-sua-ghi", naive, preseed=True)
        run("(B) atomic upsert (repo)", atomic, preseed=False)
