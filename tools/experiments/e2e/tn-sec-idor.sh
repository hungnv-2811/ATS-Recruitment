#!/usr/bin/env bash
# TN-SEC1 (that): IDOR — doi ID tren URL de xem du lieu NGUOI KHAC.
# DU DOAN: moi dong deu 403 hoac 404, khong dong nao 200.
source "$(dirname "$0")/_common.sh"
HR1=$(login hr1@ats.local); HR2=$(login hr2@ats.local)
C1=$(login ungvien1@ats.local); C2=$(login ungvien2@ats.local)
JOB1=$(curl -fsS "$API/api/hr/jobs" -H "Authorization: Bearer $HR1" | jq -r 'max_by(.applicationCount) | .id')
APP1=$(curl -fsS "$API/api/me/applications" -H "Authorization: Bearer $C1" | jq -r '.[0].id')
probe() { printf '  %-58s -> HTTP %s\n' "$1" "$(curl -s -o /dev/null -w '%{http_code}' -H "Authorization: Bearer $2" "$API$3")"; }
title "Ky vong: 403/404 o MOI dong"
probe "HR2 xem danh sach ho so tin cua HR1"        "$HR2" "/api/jobs/$JOB1/applications"
probe "HR2 xem chi tiet don cua ung vien 1"        "$HR2" "/api/applications/$APP1"
probe "HR2 tai FILE CV cua ung vien 1"             "$HR2" "/api/applications/$APP1/cv-file"
probe "Ung vien 2 xem don cua ung vien 1"          "$C2"  "/api/applications/$APP1"
probe "Ung vien 2 tai FILE CV cua ung vien 1"      "$C2"  "/api/applications/$APP1/cv-file"
probe "Ung vien 2 xem diem AI don cua ung vien 1"  "$C2"  "/api/applications/$APP1/ai-score"
probe "Khong token xem danh sach ho so"            ""     "/api/jobs/$JOB1/applications"
title "Doi chung (phai 200): chu so huu xem du lieu cua chinh minh"
probe "HR1 xem danh sach ho so tin cua minh"       "$HR1" "/api/jobs/$JOB1/applications"
probe "Ung vien 1 xem don cua minh"                "$C1"  "/api/applications/$APP1"
