#!/usr/bin/env bash
# In thông tin kết nối SQL đúng của project (cổng 14333, không phải 1433)
set -e

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"

if [ -f .env ]; then
  set -a
  # shellcheck disable=SC1090
  source <(sed 's/\r$//' .env)
  set +a
fi

SQL_SERVER="${SQL_SERVER:-localhost,14333}"
SQL_USER="${SQL_USER:-sa}"

echo "=========================================="
echo "  Kết nối SQL của project (Docker)"
echo "=========================================="
echo "  Server:   ${SQL_SERVER}"
echo "  User:     ${SQL_USER}"
echo "  Password: (xem .env → SQL_PASSWORD)"
echo ""
echo "  StudentService       → ${STUDENT_DATABASE:-StudentDb}"
echo "  ClassService         → ${CLASS_DATABASE:-ClassDb}"
echo "  NotificationService  → ${NOTIFICATION_DATABASE:-NotificationDb}"
echo ""
echo "  Lưu ý: KHÔNG dùng localhost:1433"
echo "  Đó thường là SQL Server khác trên máy (ExamDB, hospital_db...)."
echo "  Project chạy trên cổng 14333 (docker map 14333→1433)."
echo "=========================================="
echo ""

if ! docker ps --format '{{.Names}}' 2>/dev/null | grep -qx 'student-sqlserver'; then
  echo ">> Container student-sqlserver chưa chạy. Chạy: docker compose up -d"
  exit 1
fi

dotnet run --project tools/DbInit -- --list --nologo -v q
