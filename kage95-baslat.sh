#!/usr/bin/env bash
# ==============================================================================
# KAGE95 - Tek Tikla Canli Demo Baslatici (MySQL 8.4 + ASP.NET Core 10 + Vite)
# ==============================================================================
set -euo pipefail

PROJECT_DIR="/home/jagwey/İndirilenler/Projeler/kage95-proje"
API_PROJ="$PROJECT_DIR/server-dotnet/Kage95.Api/Kage95.Api.csproj"
MYSQL_CONTAINER="kage95-mysql"
API_URL="http://127.0.0.1:3001"
WEB_URL="http://127.0.0.1:5173"

# .env dosyasindan sadece guvenli baglanti bilgilerini oku (sifre ASLA yazdirilmaz)
DB_HOST_VAL="127.0.0.1"
DB_PORT_VAL="3306"
DB_NAME_VAL="kage95"
DB_USER_VAL="kage95_user"
if [[ -f "$PROJECT_DIR/.env" ]]; then
  while IFS='=' read -r k v; do
    case "$k" in
      DB_HOST) DB_HOST_VAL="${v//\"/}" ;;
      DB_PORT) DB_PORT_VAL="${v//\"/}" ;;
      DB_NAME) DB_NAME_VAL="${v//\"/}" ;;
      DB_USER) DB_USER_VAL="${v//\"/}" ;;
    esac
  done < "$PROJECT_DIR/.env"
fi

API_PID=""
WEB_PID=""

cleanup() {
  echo ""
  echo "[KAGE95] Sunucular temiz sekilde durduruluyor..."
  if [[ -n "$WEB_PID" ]] && kill -0 "$WEB_PID" 2>/dev/null; then
    kill "$WEB_PID" 2>/dev/null || true
    wait "$WEB_PID" 2>/dev/null || true
  fi
  if [[ -n "$API_PID" ]] && kill -0 "$API_PID" 2>/dev/null; then
    kill "$API_PID" 2>/dev/null || true
    wait "$API_PID" 2>/dev/null || true
  fi
  echo "[KAGE95] Tum uygulama sunuculari durduruldu. (MySQL konteyneri arka planda calismaya devam eder.)"
  exit 0
}
trap cleanup INT TERM

echo "======================================================================"
echo "  KAGE95 - Canli Demo Baslatiliyor..."
echo "======================================================================"

# 1. MySQL 8.4 Docker konteynerini kontrol et ve baslat
if ! command -v docker >/dev/null 2>&1; then
  echo "[HATA] docker komutu bulunamadi." >&2
  exit 1
fi

CONTAINER_STATE=$(docker inspect -f '{{.State.Running}}' "$MYSQL_CONTAINER" 2>/dev/null || echo "missing")
if [[ "$CONTAINER_STATE" == "missing" ]]; then
  echo "[HATA] '$MYSQL_CONTAINER' Docker konteyneri bulunamadi." >&2
  echo "       Once 'docker compose up -d' ile MySQL konteynerini olusturun." >&2
  exit 1
elif [[ "$CONTAINER_STATE" != "true" ]]; then
  echo "[1/3] MySQL konteyneri ($MYSQL_CONTAINER) baslatiliyor..."
  docker start "$MYSQL_CONTAINER" >/dev/null
else
  echo "[1/3] MySQL konteyneri ($MYSQL_CONTAINER) zaten calisiyor."
fi

echo -n "      MySQL saglik kontrolu bekleniyor"
MYSQL_READY=0
for _ in $(seq 1 45); do
  HEALTH=$(docker inspect -f '{{if .State.Health}}{{.State.Health.Status}}{{else}}none{{end}}' "$MYSQL_CONTAINER" 2>/dev/null || echo "none")
  if [[ "$HEALTH" == "healthy" ]]; then
    MYSQL_READY=1
    break
  elif [[ "$HEALTH" == "none" ]]; then
    if docker exec "$MYSQL_CONTAINER" mysqladmin ping -h 127.0.0.1 --silent >/dev/null 2>&1; then
      MYSQL_READY=1
      break
    fi
  fi
  echo -n "."
  sleep 1
done
echo ""
if [[ "$MYSQL_READY" -ne 1 ]]; then
  echo "[HATA] MySQL konteyneri zamaninda hazir olmadi." >&2
  exit 1
fi
echo "      MySQL 8.4 hazir!"

# phpMyAdmin gorsel veritabani arayuzu varsa baslat
if docker inspect kage95-phpmyadmin >/dev/null 2>&1; then
  docker start kage95-phpmyadmin >/dev/null 2>&1 || true
fi

# 2. ASP.NET Core 10 API sunucusunu baslat
echo "[2/3] ASP.NET Core 10 API baslatiliyor ($API_URL)..."
(
  cd "$PROJECT_DIR"
  export DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE=false
  exec dotnet run --project "$API_PROJ" --no-launch-profile --urls "$API_URL"
) >/tmp/kage95-api.log 2>&1 &
API_PID=$!

echo -n "      API hazirlik kontrolu (/healthz)"
API_READY=0
for _ in $(seq 1 45); do
  if ! kill -0 "$API_PID" 2>/dev/null; then
    echo ""
    echo "[HATA] ASP.NET Core API baslatilamadi. Son loglar (/tmp/kage95-api.log):" >&2
    tail -n 30 /tmp/kage95-api.log >&2 || true
    exit 1
  fi
  if curl -fsS "$API_URL/healthz" >/dev/null 2>&1; then
    API_READY=1
    break
  fi
  echo -n "."
  sleep 1
done
echo ""
if [[ "$API_READY" -ne 1 ]]; then
  echo "[HATA] API /healthz zaman asimina ugradi (/tmp/kage95-api.log)." >&2
  cleanup
fi
echo "      ASP.NET Core 10 API hazir!"

# 3. React + Vite gelistirme sunucusunu baslat
echo "[3/3] React Vite istemcisi baslatiliyor ($WEB_URL)..."
(
  cd "$PROJECT_DIR"
  exec npm run dev -- --host 127.0.0.1 --port 5173
) >/tmp/kage95-web.log 2>&1 &
WEB_PID=$!

echo -n "      Vite hazirlik kontrolu"
WEB_READY=0
for _ in $(seq 1 30); do
  if ! kill -0 "$WEB_PID" 2>/dev/null; then
    echo ""
    echo "[HATA] Vite sunucusu baslatilamadi. Son loglar (/tmp/kage95-web.log):" >&2
    tail -n 30 /tmp/kage95-web.log >&2 || true
    cleanup
  fi
  if curl -fsS "$WEB_URL" >/dev/null 2>&1; then
    WEB_READY=1
    break
  fi
  echo -n "."
  sleep 1
done
echo ""
if [[ "$WEB_READY" -ne 1 ]]; then
  echo "[HATA] Vite sunucusu zaman asimina ugradi (/tmp/kage95-web.log)." >&2
  cleanup
fi
echo "      React Vite hazir!"

echo ""
echo "======================================================================"
echo "  KAGE95 CANLI DEMO HAZIR!"
echo "======================================================================"
echo "  Web Uygulamasi : $WEB_URL"
echo "  Swagger API    : $API_URL/swagger"
echo "  Health Check   : $API_URL/healthz"
echo "----------------------------------------------------------------------"
echo "  DBeaver (MySQL 8.4) Baglanti Bilgileri (DBeaver'da kayitli: 'KAGE95 MySQL 8.4 (Docker)'):"
echo "    Host         : $DB_HOST_VAL"
echo "    Port         : $DB_PORT_VAL"
echo "    Database     : $DB_NAME_VAL"
echo "    Username     : $DB_USER_VAL"
echo "    Password     : (.env dosyasindaki DB_PASSWORD degeri)"
echo "----------------------------------------------------------------------"
echo "  Loglar         : /tmp/kage95-api.log  |  /tmp/kage95-web.log"
echo "  Durdurmak icin : Ctrl+C"
echo "======================================================================"

wait "$API_PID" "$WEB_PID"
