#!/usr/bin/env bash
# Dừng toàn bộ backend + frontend của dự án
set -e

ROOT="$(cd "$(dirname "$0")" && pwd)"
# shellcheck disable=SC1091
source "$ROOT/scripts/port-utils.sh"

echo ">> Dừng process dự án (concurrently, dotnet, vite)..."
kill_project_processes "$ROOT"
kill_all_app_ports

if ! wait_ports_free 15; then
  echo ">> Cảnh báo: một số port chưa giải phóng hoàn toàn."
  exit 1
fi

echo ">> Đã dừng backend + frontend."
echo "   (Docker SQL/RabbitMQ/Redis vẫn chạy — dùng 'docker compose down' để tắt)"
