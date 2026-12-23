#!/usr/bin/env bash
# TN-Q2 (that, tren Docker): kill Worker khi dang cham 1 CV -> CV do co bi "ket" khong?
# DU DOAN (tu doc code RedisScreeningQueue + ScreeningWorker):
#   - viec dang xu ly da bi RPOP khoi Redis -> mat han, khong ai lam lai
#   - ai_scores cua don do ket o 'Processing'; screening_jobs ket o 'Running' mai mai
# Dieu kien: chay voi compose.hang-openai.yml de moi CV mat ~30s (cua so de kill rong).
source "$(dirname "$0")/_common.sh"
: "${EXTRA_COMPOSE:?Hay dat EXTRA_COMPOSE=\"-f tools/experiments/e2e/compose.hang-openai.yml\"}"

title "0. Dung stack voi OpenAI 'treo'"
"${DC[@]}" up -d --build api worker
for i in $(seq 1 60); do curl -fs "$API/health" >/dev/null && break; sleep 2; done

title "1. HR1 chon tin co nhieu ho so nhat va bat dau sang loc lo"
HR=$(login hr1@ats.local)
JOB=$(curl -fsS "$API/api/hr/jobs" -H "Authorization: Bearer $HR" | jq -r 'max_by(.applicationCount) | .id')
note "job = $JOB"
SJ=$(curl -sS -X POST "$API/api/screening-jobs" -H "Authorization: Bearer $HR" \
      -H 'Content-Type: application/json' -d "{\"jobId\":\"$JOB\"}")
echo "$SJ" | jq .
SJID=$(echo "$SJ" | jq -r '.id // empty')

title "2. Cho 10s (worker dang treo o CV dau tien) roi KILL -9 worker"
sleep 10
"${DC[@]}" kill worker
note "Redis con lai: $("${DC[@]}" exec -T queue redis-cli LLEN ats:aiscreening:queue) viec"
sql "SELECT screening_status, count(*) FROM aiscreening.ai_scores s
     JOIN recruitment.applications a ON a.id = s.application_id
     WHERE a.job_id = '$JOB' GROUP BY 1 ORDER BY 1;"

title "3. Khoi dong lai worker, cho het lo (moi CV ~30s)"
"${DC[@]}" start worker
TOTAL=$(sql "SELECT target_count FROM aiscreening.screening_jobs WHERE id = '$SJID';")
WAIT=$(( (TOTAL + 1) * 32 )); note "Cho ${WAIT}s cho $TOTAL CV..."; sleep "$WAIT"

title "4. KET QUA (so voi du doan)"
sql "SELECT status, target_count, done_count, failed_count, finished_at IS NOT NULL AS xong
     FROM aiscreening.screening_jobs WHERE id = '$SJID';"
sql "SELECT screening_status, count(*) FROM aiscreening.ai_scores s
     JOIN recruitment.applications a ON a.id = s.application_id
     WHERE a.job_id = '$JOB' GROUP BY 1 ORDER BY 1;"
note "Neu thay 1 dong 'Processing' va lo van 'Running' voi done+failed = target-1 => du doan DUNG."
