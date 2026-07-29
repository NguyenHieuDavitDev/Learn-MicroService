#!/usr/bin/env bash
# Tiện ích dừng process và chờ port giải phóng (macOS/Linux)

APP_PORTS=(5080 5001 5002 5003 5004 5005 5006 5007 5008 5009 5010 5011 5012 5013 5014 5015 5016 5017 5018 5019 5020 5021 5173 5174)

pids_on_port() {
  local port="$1"
  lsof -tiTCP:"$port" -sTCP:LISTEN 2>/dev/null || true
}

kill_port_listeners() {
  local port="$1"
  local pids
  pids="$(pids_on_port "$port")"
  if [ -n "$pids" ]; then
    echo ">> Dừng process trên port $port"
    # shellcheck disable=SC2086
    kill -9 $pids 2>/dev/null || true
  fi
}

kill_all_app_ports() {
  for port in "${APP_PORTS[@]}"; do
    kill_port_listeners "$port"
  done
}

kill_project_processes() {
  local root="$1"
  # Dừng wrapper npm/concurrently/vite/dotnet còn sót từ lần chạy trước
  pkill -f "${root}/.*concurrently -k" 2>/dev/null || true
  pkill -f "concurrently -k.*${root}" 2>/dev/null || true
  pkill -f "dotnet run --no-build --project ${root}/backend/" 2>/dev/null || true
  pkill -f "${root}/frontend.*node.*vite" 2>/dev/null || true
}

wait_ports_free() {
  local timeout="${1:-30}"
  local deadline=$((SECONDS + timeout))

  while [ "$SECONDS" -lt "$deadline" ]; do
    local busy=false
    for port in "${APP_PORTS[@]}"; do
      local pids
      pids="$(pids_on_port "$port")"
      if [ -n "$pids" ]; then
        busy=true
        echo ">> Port $port vẫn bận, đang giải phóng..."
        # shellcheck disable=SC2086
        kill -9 $pids 2>/dev/null || true
      fi
    done
    if [ "$busy" = false ]; then
      return 0
    fi
    sleep 0.5
  done

  echo ">> Lỗi: các port vẫn bận sau ${timeout}s:"
  for port in "${APP_PORTS[@]}"; do
    local pids
    pids="$(pids_on_port "$port")"
    if [ -n "$pids" ]; then
      echo "   - port $port: PID $pids"
      lsof -nP -iTCP:"$port" -sTCP:LISTEN 2>/dev/null || true
    fi
  done
  return 1
}
