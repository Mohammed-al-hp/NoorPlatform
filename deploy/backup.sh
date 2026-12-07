#!/usr/bin/env bash
# ═══════════════════════════════════════════════════════════════
# منصة نور — نسخ احتياطي يومي لقاعدة البيانات وملفات المكتبة
#
# التشغيل اليدوي (من مجلد المشروع على السيرفر):
#   ./deploy/backup.sh
# التشغيل اليومي التلقائي الساعة 2:30 فجراً (crontab -e):
#   30 2 * * * cd /opt/noor && ./deploy/backup.sh >> /var/log/noor-backup.log 2>&1
#
# الناتج في BACKUP_DIR (الافتراضي ./backups):
#   noor-db-YYYY-MM-DD_HHMM.bak        نسخة كاملة من قاعدة البيانات
#   noor-uploads-YYYY-MM-DD_HHMM.tar.gz ملفات المكتبة (PDF)
# ويُحذف ما هو أقدم من KEEP_DAYS يوماً (الافتراضي 14).
#
# مهم: هذه النسخ على السيرفر نفسه. انسخها أيضاً خارجه (انظر deploy/README.md — «نسخة خارج السيرفر»).
# ═══════════════════════════════════════════════════════════════
set -euo pipefail

cd "$(dirname "$0")/.."

if [[ -f .env ]]; then
  set -a; source .env; set +a
fi

: "${DB_PASSWORD:?DB_PASSWORD غير معرّف في .env}"
BACKUP_DIR="${BACKUP_DIR:-./backups}"
KEEP_DAYS="${KEEP_DAYS:-14}"
DB_CONTAINER="${DB_CONTAINER:-noor_db}"
DB_NAME="${DB_NAME:-NoorPlatformDb}"
API="${API_CONTAINER:-noor_api}"
UPLOADS_VOLUME="${UPLOADS_VOLUME:-$(docker inspect -f '{{range .Mounts}}{{if eq .Destination "/app/wwwroot/uploads"}}{{.Name}}{{end}}{{end}}' "$API")}"
: "${UPLOADS_VOLUME:?تعذر تحديد volume ملفات المكتبة — هل الحاوية $API موجودة؟}"

stamp="$(date +%F_%H%M)"
mkdir -p "$BACKUP_DIR"
echo "[$(date '+%F %T')] بدء النسخ الاحتياطي ($stamp)"

# 1) قاعدة البيانات: BACKUP داخل الحاوية ثم نقل الملف للسيرفر
tmp="/var/opt/mssql/data/noor-backup-$stamp.bak"
docker exec "$DB_CONTAINER" /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P "$DB_PASSWORD" -C -b \
  -Q "BACKUP DATABASE [$DB_NAME] TO DISK = N'$tmp' WITH INIT, COMPRESSION, CHECKSUM"
docker cp "$DB_CONTAINER:$tmp" "$BACKUP_DIR/noor-db-$stamp.bak"
docker exec "$DB_CONTAINER" rm -f "$tmp"

# 2) ملفات المكتبة
docker run --rm \
  -v "$UPLOADS_VOLUME":/data:ro \
  -v "$(cd "$BACKUP_DIR" && pwd)":/backup \
  alpine tar czf "/backup/noor-uploads-$stamp.tar.gz" -C /data .

# 3) حذف النسخ القديمة
find "$BACKUP_DIR" -maxdepth 1 -type f \( -name 'noor-db-*.bak' -o -name 'noor-uploads-*.tar.gz' \) \
  -mtime +"$KEEP_DAYS" -delete

ls -lh "$BACKUP_DIR/noor-db-$stamp.bak" "$BACKUP_DIR/noor-uploads-$stamp.tar.gz"
echo "[$(date '+%F %T')] تم النسخ الاحتياطي بنجاح"
