#!/usr/bin/env bash
# ═══════════════════════════════════════════════════════════════
# منصة نور — استرجاع نسخة احتياطية (يستبدل البيانات الحالية بالكامل!)
#
#   ./deploy/restore.sh backups/noor-db-2026-12-08_0230.bak [backups/noor-uploads-2026-12-08_0230.tar.gz]
#
# يوقف المنصة أثناء الاسترجاع ثم يعيد تشغيلها. ملف المكتبة اختياري.
# ═══════════════════════════════════════════════════════════════
set -euo pipefail

cd "$(dirname "$0")/.."
if [[ -f .env ]]; then
  set -a; source .env; set +a
fi

DB_FILE="${1:?حدد ملف قاعدة البيانات (.bak)}"
UPLOADS_FILE="${2:-}"
: "${DB_PASSWORD:?DB_PASSWORD غير معرّف في .env}"
DB_CONTAINER="${DB_CONTAINER:-noor_db}"
API_CONTAINER="${API_CONTAINER:-noor_api}"
DB_NAME="${DB_NAME:-NoorPlatformDb}"
API="$API_CONTAINER"
UPLOADS_VOLUME="${UPLOADS_VOLUME:-$(docker inspect -f '{{range .Mounts}}{{if eq .Destination "/app/wwwroot/uploads"}}{{.Name}}{{end}}{{end}}' "$API")}"
: "${UPLOADS_VOLUME:?تعذر تحديد volume ملفات المكتبة — هل الحاوية $API موجودة؟}"

[[ -f "$DB_FILE" ]] || { echo "الملف غير موجود: $DB_FILE"; exit 1; }
[[ -z "$UPLOADS_FILE" || -f "$UPLOADS_FILE" ]] || { echo "الملف غير موجود: $UPLOADS_FILE"; exit 1; }

read -r -p "سيُستبدل كل محتوى قاعدة البيانات الحالية بالنسخة $DB_FILE. اكتب نعم للمتابعة: " answer
[[ "$answer" == "نعم" ]] || { echo "أُلغي"; exit 1; }

echo "إيقاف المنصة..."
docker stop "$API_CONTAINER" >/dev/null

tmp="/var/opt/mssql/data/noor-restore.bak"
docker cp "$DB_FILE" "$DB_CONTAINER:$tmp"
docker exec -u 0 "$DB_CONTAINER" chown mssql "$tmp" 2>/dev/null || true
docker exec "$DB_CONTAINER" /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P "$DB_PASSWORD" -C -b \
  -Q "IF DB_ID(N'$DB_NAME') IS NOT NULL ALTER DATABASE [$DB_NAME] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
      RESTORE DATABASE [$DB_NAME] FROM DISK = N'$tmp' WITH REPLACE, CHECKSUM;
      ALTER DATABASE [$DB_NAME] SET MULTI_USER;"
docker exec "$DB_CONTAINER" rm -f "$tmp"
echo "تم استرجاع قاعدة البيانات"

if [[ -n "$UPLOADS_FILE" ]]; then
  docker run --rm \
    -v "$UPLOADS_VOLUME":/data \
    -v "$(cd "$(dirname "$UPLOADS_FILE")" && pwd)":/backup:ro \
    alpine sh -c "rm -rf /data/* && tar xzf /backup/$(basename "$UPLOADS_FILE") -C /data"  # tar بصلاحية root يحفظ مالك الملفات الأصلي
  echo "تم استرجاع ملفات المكتبة"
fi

echo "تشغيل المنصة..."
docker start "$API_CONTAINER" >/dev/null
echo "تم. افتح المنصة وتأكد من البيانات."
