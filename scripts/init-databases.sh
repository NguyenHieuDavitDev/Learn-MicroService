#!/usr/bin/env bash
# Tạo đủ database cho từng service (database-per-service) — xem docker/sql/init-databases.sql
set -e

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"

if ! docker ps --format '{{.Names}}' | grep -qx 'student-sqlserver'; then
  echo ">> Bỏ qua init DB: container student-sqlserver chưa chạy"
  exit 0
fi

echo ">> Khởi tạo database riêng cho từng service (21 DB: StudentDb … QaDb)..."
dotnet run --project tools/DbInit --nologo -v q
