#!/usr/bin/env bash
# TN-CON (that, qua HTTP): 2 cuoc dua tren API that.
#  (a) 30 request preview DONG THOI cua 1 ung vien, han muc 20  -> du doan: 20 x 200, 10 x 429, 0 x 500
#  (b) 20 request NOP DON dong thoi vao cung 1 tin              -> du doan: 1 x 201, 19 x 409, 0 x 500
# Chay voi stack mac dinh (AiProvider=Fake, khong ton tien).
source "$(dirname "$0")/_common.sh"
N_PREVIEW=${N_PREVIEW:-30}; N_APPLY=${N_APPLY:-20}

title "(a) Han muc preview: $N_PREVIEW request song song (ungvien3)"
C=$(login ungvien3@ats.local)
CV=$(curl -fsS "$API/api/me/cvs" -H "Authorization: Bearer $C" | jq -r '.[0].id')
JOB=$(curl -fsS "$API/api/jobs?pageSize=1" | jq -r '(.items // .)[0].id')
sql "DELETE FROM aiscreening.ai_usage_quotas q USING identity.users u WHERE q.user_id=u.id AND u.email='ungvien3@ats.local';" >/dev/null
seq "$N_PREVIEW" | xargs -P "$N_PREVIEW" -I{} curl -s -o /dev/null -w '%{http_code}\n' -X POST "$API/api/ai/score-preview" \
  -H "Authorization: Bearer $C" -H 'Content-Type: application/json' -d "{\"cvId\":\"$CV\",\"jobId\":\"$JOB\"}" | sort | uniq -c
sql "SELECT preview_count FROM aiscreening.ai_usage_quotas q JOIN identity.users u ON u.id=q.user_id WHERE u.email='ungvien3@ats.local';"

title "(b) Nop trung: $N_APPLY request song song vao 1 tin CHUA nop (ungvien4)"
C=$(login ungvien4@ats.local)
CV=$(curl -fsS "$API/api/me/cvs" -H "Authorization: Bearer $C" | jq -r '.[0].id')
APPLIED=$(curl -fsS "$API/api/me/applications" -H "Authorization: Bearer $C" | jq -r '[.[].jobId]')
JOB=$(curl -fsS "$API/api/jobs?pageSize=50" | jq -r --argjson a "$APPLIED" '[(.items // .)[] | select(.id as $i | $a | index($i) | not)][0].id')
note "job = $JOB"
seq "$N_APPLY" | xargs -P "$N_APPLY" -I{} curl -s -o /dev/null -w '%{http_code}\n' -X POST "$API/api/applications" \
  -H "Authorization: Bearer $C" -H 'Content-Type: application/json' -d "{\"jobId\":\"$JOB\",\"cvId\":\"$CV\"}" | sort | uniq -c
sql "SELECT count(*) AS so_don_trong_db FROM recruitment.applications a JOIN recruitment.candidates c ON c.id=a.candidate_id
     JOIN identity.users u ON u.id=c.user_id WHERE u.email='ungvien4@ats.local' AND a.job_id='$JOB';"
