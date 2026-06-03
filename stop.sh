#!/usr/bin/env bash
# Dừng các service đang chạy trên port 5000, 5001, 5002, 5003, 5173
set -e

for port in 5000 5001 5002 5003 5173; do
  pids=$(lsof -ti :"$port" 2>/dev/null || true)
  if [ -n "$pids" ]; then
    echo ">> Dừng process trên port $port"
    echo "$pids" | xargs kill -9 2>/dev/null || true
  fi
done

echo ">> Đã dừng backend + frontend."
echo "   (Docker SQL/RabbitMQ vẫn chạy — dùng 'docker compose down' để tắt)"
