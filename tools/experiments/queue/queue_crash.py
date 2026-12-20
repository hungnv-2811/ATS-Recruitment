"""TN-Q1: Kill Worker giua chung (kill -9) — mat viec hay khong?

Mo phong DUNG lenh Redis ma repo dung (RedisScreeningQueue.cs):
  API:    LPUSH ats:aiscreening:queue <json>
  Worker: RPOP  ats:aiscreening:queue  -> xu ly (goi AI ~ HANDLE_SEC giay) -> ghi ket qua
So voi phuong an sua (reliable queue):
  Worker: LMOVE queue -> processing (nguyen tu) -> xu ly -> LREM processing (ACK)
  Khoi dong: day het 'processing' ve lai 'queue' (recovery)  => at-least-once

Can:   pip install redis   (chi dung key exp:*, khong dung vao hang doi that ats:aiscreening:queue)
Chay:  python3 queue_crash.py rpop     |  python3 queue_crash.py lmove
       CRASH_BEFORE_ACK=1 python3 queue_crash.py lmove   (chet giua "ghi xong" va "ACK" -> trung lap)
"""
import json, os, signal, subprocess, sys, time, uuid
import redis

MODE = sys.argv[1] if len(sys.argv) > 1 else "rpop"
N_TASKS, HANDLE_SEC, KILL_AFTER = 30, 0.3, 1.0
Q, P, DONE, HANDLED = "exp:queue", "exp:processing", "exp:done", "exp:handled_count"
REDIS_URL = os.environ.get("REDIS_URL", "redis://localhost:6379/0")   # Redis cua docker compose
r = redis.Redis.from_url(REDIS_URL, decode_responses=True)

def worker_loop(mode):
    """Chay trong tien trinh con: chinh la 'Worker' bi giet."""
    rr = redis.Redis.from_url(REDIS_URL, decode_responses=True)
    if mode == "lmove":                       # recovery khi khoi dong
        while rr.lmove(P, Q, "RIGHT", "RIGHT"):
            pass
    while True:
        raw = rr.rpop(Q) if mode == "rpop" else rr.lmove(Q, P, "RIGHT", "LEFT")
        if raw is None:
            return
        task = json.loads(raw)
        time.sleep(HANDLE_SEC)                # dang goi OpenAI...
        rr.sadd(DONE, task["applicationId"])  # = upsert ai_scores theo application_id (unique) -> idempotent
        rr.incr(HANDLED)                      # = UpdateProgress DoneCount+1 -> KHONG idempotent
        if os.environ.get("CRASH_BEFORE_ACK") and rr.incr("exp:crash_once") == 3:
            os._exit(137)                     # chet DUNG khe ho: da ghi ket qua, CHUA kip ACK
        if mode == "lmove":
            rr.lrem(P, 1, raw)                # ACK

if __name__ == "__main__" and len(sys.argv) > 2 and sys.argv[2] == "--child":
    worker_loop(MODE); sys.exit(0)

r.delete(Q, P, DONE, HANDLED, "exp:crash_once")
ids = [str(uuid.uuid4()) for _ in range(N_TASKS)]
for i in ids:
    r.lpush(Q, json.dumps({"applicationId": i, "screeningJobId": "lo-1"}))
print(f"[{MODE}] Da xep {N_TASKS} viec. Moi viec mat {HANDLE_SEC}s. Kill -9 worker sau {KILL_AFTER}s.")

child = subprocess.Popen([sys.executable, __file__, MODE, "--child"])
if os.environ.get("CRASH_BEFORE_ACK"):
    child.wait()                              # tu chet o viec thu 3
else:
    time.sleep(KILL_AFTER)
    os.kill(child.pid, signal.SIGKILL); child.wait()
print(f"  Sau khi kill: done={r.scard(DONE)}  con trong queue={r.llen(Q)}  processing={r.llen(P)}")

child = subprocess.Popen([sys.executable, __file__, MODE, "--child"]); child.wait()   # khoi dong lai
done, handled = r.scard(DONE), int(r.get(HANDLED) or 0)
print(f"  Sau khi chay lai: ung vien co diem={done}/{N_TASKS}  MAT={N_TASKS-done}  "
      f"so lan xu ly={handled} (trung lap={handled-done})")
