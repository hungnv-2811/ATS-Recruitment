#!/usr/bin/env bash
# TN-NET1 lo 100 CV khi OpenAI treo (NFR-07). Chay tu thu muc goc repo; stack rieng `ats-exp`, khong dung du lieu demo.
# Ket qua va cach doc: docs/kiem-chung/ket-qua/. Don dep: python tools/experiments/e2e/live.py down
set -euo pipefail
python3 "$(dirname "$0")/live.py" up hang batch100
