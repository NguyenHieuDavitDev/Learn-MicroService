#!/usr/bin/env bash
# Chạy toàn bộ dự án bằng 1 lệnh: ./start.sh hoặc npm start
set -e

ROOT="$(cd "$(dirname "$0")" && pwd)"
cd "$ROOT"

if [ ! -d "node_modules" ]; then
  echo ">> Cài dependency (concurrently, wait-on)..."
  npm install --silent
fi
if [ ! -d "frontend/node_modules" ]; then
  echo ">> Cài dependency frontend..."
  npm install --prefix frontend --silent
fi

echo ">> Dừng process cũ (nếu có)..."
bash stop.sh

echo ">> Khởi động SQL Server + RabbitMQ (chờ healthy)..."
docker compose up -d --wait

echo ">> Build backend (1 lần, tránh xung đột file)..."
dotnet build --nologo -v q

echo ""
echo "=========================================="
echo "  Gateway:      http://localhost:5000"
echo "  Frontend:     http://localhost:5173"
echo "  RabbitMQ UI:  http://localhost:15672"
echo "  Nhấn Ctrl+C để dừng tất cả services"
echo "=========================================="
echo ""

npx concurrently -k \
  -n "notification,student,class,gateway,frontend" \
  -c "blue,green,cyan,yellow,magenta" \
  "dotnet run --no-build --project backend/NotificationService" \
  "dotnet run --no-build --project backend/StudentService" \
  "dotnet run --no-build --project backend/ClassService" \
  "dotnet run --no-build --project backend/Gateway" \
  "npm run dev --prefix frontend"
