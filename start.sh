#!/usr/bin/env bash
# Chạy toàn bộ dự án bằng 1 lệnh: ./start.sh hoặc npm start
set -e

ROOT="$(cd "$(dirname "$0")" && pwd)"
cd "$ROOT"
# shellcheck disable=SC1091
source "$ROOT/scripts/port-utils.sh"

if [ -f .env ]; then
  set -a
  # shellcheck disable=SC1090
  source <(sed 's/\r$//' .env)
  set +a
fi

if [ ! -d "node_modules" ]; then
  echo ">> Cài dependency (concurrently, wait-on)..."
  npm install --silent
fi
if [ ! -d "frontend/node_modules" ]; then
  echo ">> Cài dependency frontend..."
  npm install --prefix frontend --silent
fi

echo ">> Dừng process cũ (nếu có)..."
bash stop.sh || true
if ! wait_ports_free 30; then
  echo ">> Không thể khởi động: port 5080–5021 hoặc 5173 vẫn bị chiếm."
  echo ">> Chạy: npm run stop   hoặc   lsof -i :5080"
  exit 1
fi

echo ">> Khởi động SQL Server + RabbitMQ (chờ healthy)..."
docker compose up -d --wait

echo ">> Build backend + DbInit..."
dotnet build --nologo -v q

echo ">> Tạo database cho từng service (dùng SA từ .env)..."
chmod +x scripts/init-databases.sh
bash scripts/init-databases.sh

echo ""
echo "=========================================="
echo "  Gateway:      http://localhost:5080"
echo "  Frontend:     http://localhost:5173"
echo "  RabbitMQ UI:  http://localhost:15672"
echo "  Redis:        localhost:6379"
echo "  SQL Server:   ${SQL_SERVER:-localhost,14333}  (KHÔNG dùng :1433)"
echo "  Databases:    ${STUDENT_DATABASE:-StudentDb}, ${CLASS_DATABASE:-ClassDb}, ${NOTIFICATION_DATABASE:-NotificationDb}, ${USERS_DATABASE:-UsersDb}, ${ROLES_DATABASE:-RolesDb}, ${AUTH_DATABASE:-AuthDb}, ${USERPROFILES_DATABASE:-UserProfilesDb}, ${PERMISSIONS_DATABASE:-PermissionsDb}, ${POSITIONS_DATABASE:-PositionsDb}, ${DEPARTMENTS_DATABASE:-DepartmentsDb}, ${TYPES_DATABASE:-TypesDb}, ${CONTRACTS_DATABASE:-ContractsDb}, ${INSURANCE_DATABASE:-InsuranceDb}, ${CERTIFICATES_DATABASE:-CertificatesDb}, ${EXPERIENCES_DATABASE:-ExperiencesDb}, ${RESEARCH_WORKS_DATABASE:-ResearchWorksDb}, ${COURSES_DATABASE:-CoursesDb}, ${CHAPTERS_DATABASE:-ChaptersDb}, ${LESSONS_DATABASE:-LessonsDb}, ${ARTICLES_DATABASE:-ArticlesDb}, ${QA_DATABASE:-QaDb}"
echo "  Xem chi tiết: npm run db:info"
echo "  Nhấn Ctrl+C để dừng tất cả services"
echo "=========================================="
echo ""

npx concurrently -k \
  -n "notification,student,class,permissions,roles,profiles,positions,departments,types,contracts,insurance,certificates,experiences,research,courses,chapters,lessons,articles,qa,users,auth,gateway,frontend" \
  -c "blue,green,cyan,magenta,red,white,yellow,gray,black,blackBright,cyanBright,magentaBright,redBright,blueBright,cyanBright,whiteBright,green,magenta,red,yellowBright,greenBright,white,blueBright" \
  "dotnet run --no-build --project backend/NotificationService" \
  "dotnet run --no-build --project backend/StudentService" \
  "dotnet run --no-build --project backend/ClassService" \
  "dotnet run --no-build --project backend/PermissionsService" \
  "npx wait-on -t 120000 tcp:5008 && dotnet run --no-build --project backend/RolesService" \
  "dotnet run --no-build --project backend/UserProfilesService" \
  "npx wait-on -t 120000 tcp:5008 && dotnet run --no-build --project backend/PositionsService" \
  "dotnet run --no-build --project backend/DepartmentsService" \
  "dotnet run --no-build --project backend/TypesService" \
  "npx wait-on -t 120000 tcp:5011 tcp:5005 && dotnet run --no-build --project backend/ContractsService" \
  "npx wait-on -t 120000 tcp:5005 && dotnet run --no-build --project backend/InsuranceService" \
  "npx wait-on -t 120000 tcp:5005 && dotnet run --no-build --project backend/CertificatesService" \
  "npx wait-on -t 120000 tcp:5005 && dotnet run --no-build --project backend/ExperiencesService" \
  "npx wait-on -t 120000 tcp:5005 && dotnet run --no-build --project backend/ResearchWorksService" \
  "npx wait-on -t 120000 tcp:5005 && dotnet run --no-build --project backend/CoursesService" \
  "npx wait-on -t 120000 tcp:5017 && dotnet run --no-build --project backend/ChaptersService" \
  "npx wait-on -t 120000 tcp:5018 && dotnet run --no-build --project backend/LessonsService" \
  "npx wait-on -t 120000 tcp:5005 && dotnet run --no-build --project backend/ArticlesService" \
  "npx wait-on -t 120000 tcp:5005 && dotnet run --no-build --project backend/QaService" \
  "npx wait-on -t 120000 tcp:5006 tcp:5007 tcp:5009 && dotnet run --no-build --project backend/UsersService" \
  "npx wait-on -t 120000 tcp:5005 && dotnet run --no-build --project backend/AuthService" \
  "npx wait-on -t 120000 tcp:5001 tcp:5002 tcp:5003 tcp:5004 tcp:5005 tcp:5006 tcp:5007 tcp:5008 tcp:5009 tcp:5010 tcp:5011 tcp:5012 tcp:5013 tcp:5014 tcp:5015 tcp:5016 tcp:5017 tcp:5018 tcp:5019 tcp:5020 tcp:5021 && dotnet run --no-build --project backend/Gateway" \
  "npx wait-on -t 120000 tcp:5080 && npm run dev --prefix frontend"
