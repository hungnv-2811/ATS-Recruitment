#!/usr/bin/env bash
# TN-NET1 (that): OpenAI "chet im" -> moi CV mat bao lau, tang nao tra diem?
# DU DOAN: ~30s/CV (het ngan sach Ai:PreviewTimeoutSeconds) roi roi xuong Keyword; khong circuit breaker.
source "$(dirname "$0")/_common.sh"
: "${EXTRA_COMPOSE:?Hay dat EXTRA_COMPOSE=\"-f tools/experiments/e2e/compose.hang-openai.yml\"}"
"${DC[@]}" up -d --build api worker
for i in $(seq 1 60); do curl -fs "$API/health" >/dev/null && break; sleep 2; done

title "1. Preview (dong bo, UC-05) cua ung vien: do thoi gian phan hoi"
C=$(login ungvien1@ats.local)
CV=$(curl -fsS "$API/api/me/cvs" -H "Authorization: Bearer $C" | jq -r '.[0].id')
JOB=$(curl -fsS "$API/api/jobs?pageSize=1" | jq -r '(.items // .)[0].id')
curl -sS -o /tmp/preview.json -w 'HTTP %{http_code}  thoi_gian=%{time_total}s\n' -X POST "$API/api/ai/score-preview" \
  -H "Authorization: Bearer $C" -H 'Content-Type: application/json' -d "{\"cvId\":\"$CV\",\"jobId\":\"$JOB\"}"
jq '{score, adapterUsed}' /tmp/preview.json 2>/dev/null || cat /tmp/preview.json

title "2. Lo sang loc: theo doi tien do moi 15s trong 2 phut"
HR=$(login hr2@ats.local)
J=$(curl -fsS "$API/api/hr/jobs" -H "Authorization: Bearer $HR" | jq -r 'max_by(.applicationCount) | .id')
SJID=$(curl -sS -X POST "$API/api/screening-jobs" -H "Authorization: Bearer $HR" -H 'Content-Type: application/json' \
        -d "{\"jobId\":\"$J\"}" | jq -r '.id')
for t in 15 30 45 60 75 90 105 120; do
  sleep 15; echo "t=${t}s  $(sql "SELECT done_count||'/'||target_count FROM aiscreening.screening_jobs WHERE id='$SJID';")"
done
sql "SELECT adapter_used, count(*) FROM aiscreening.ai_scores s JOIN recruitment.applications a ON a.id=s.application_id
     WHERE a.job_id='$J' AND s.scored_at > now() - interval '5 minutes' GROUP BY 1;"
note "Du doan: ~2 CV/phut, adapter_used = Keyword."
