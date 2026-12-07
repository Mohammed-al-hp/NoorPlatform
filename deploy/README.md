# تشغيل منصة نور على السيرفر

دليل مختصر لسيرفر Ubuntu عليه Docker. الأوامر تُنفَّذ في مجلد المشروع على السيرفر (مثلاً `/opt/noor`).

## 1) الإعداد الأول

```bash
cp deploy/.env.example .env
nano .env                      # املأ كلمات المرور والمفتاح والنطاق
docker compose up -d --build
docker compose ps              # يجب أن تظهر الحاويتان healthy خلال دقيقة
```

ما يضمنه `docker-compose.yml`:
- **قاعدة البيانات غير مكشوفة للإنترنت**: لا منفذ منشور، وهي متاحة للمنصة فقط داخل شبكة Docker.
- **المنصة على `127.0.0.1:8080`** فقط، أي أن الوصول إليها لا يكون إلا عبر الوكيل العكسي (HTTPS).
- **ملفات المكتبة في volume دائم** (`noor_uploads`)، فلا تضيع عند التحديث.
- **السجلات** محدودة الحجم (5 ملفات × 20MB) حتى لا يمتلئ القرص.

## 2) الوكيل العكسي و HTTPS (Caddy)

```bash
sudo apt install -y caddy
```

محتوى `/etc/caddy/Caddyfile`:

```
noor.example.ly {
    encode gzip
    reverse_proxy 127.0.0.1:8080
}
```

```bash
sudo systemctl reload caddy    # Caddy يصدر شهادة HTTPS مجانية تلقائياً
```

Caddy يمرر عنوان الزائر الحقيقي في `X-Forwarded-For`، والمنصة تثق بهذه الترويسة من شبكة Docker فقط (`PROXY_NETWORK`). هكذا يُحسب حدّ محاولات الدخول لكل شخص على حدة.

## 3) الجدار الناري

```bash
sudo ufw allow OpenSSH
sudo ufw allow 80,443/tcp
sudo ufw enable
```

## 4) النسخ الاحتياطي اليومي

```bash
chmod +x deploy/backup.sh deploy/restore.sh
./deploy/backup.sh             # تجربة يدوية أولى: تأكد من ظهور الملفين في backups/
crontab -e
```

أضف السطر:

```
30 2 * * * cd /opt/noor && ./deploy/backup.sh >> /var/log/noor-backup.log 2>&1
```

كل ليلة تُحفظ نسخة كاملة من قاعدة البيانات وملفات المكتبة، ويُحذف ما هو أقدم من 14 يوماً.

### نسخة خارج السيرفر (ضرورية)
النسخة على السيرفر نفسه لا تحمي من تعطله أو اختراقه. اختر طريقة واحدة على الأقل:
- **أسبوعياً يدوياً:** `scp` من جهازك: `scp -r user@server:/opt/noor/backups ./noor-backups`.
- **تلقائياً:** `rclone` إلى Google Drive أو مساحة تخزين، بسطر cron بعد النسخ:
  `0 4 * * * rclone sync /opt/noor/backups gdrive:noor-backups`.

### الاسترجاع
```bash
./deploy/restore.sh backups/noor-db-2026-12-08_0230.bak backups/noor-uploads-2026-12-08_0230.tar.gz
```
يوقف المنصة، ويستبدل البيانات بعد تأكيدك بكتابة «نعم»، ثم يعيد تشغيلها.
**جرّب الاسترجاع مرة واحدة على الأقل بعد الإعداد**، فالنسخة التي لم تُجرَّب لا يُعتمد عليها.

## 5) التحديث إلى نسخة جديدة

```bash
./deploy/backup.sh             # نسخة قبل التحديث دائماً
git pull
docker compose up -d --build   # الترحيلات (Migrations) تُطبَّق تلقائياً عند التشغيل
```

## 6) المراقبة

- `docker compose ps`: حالة الحاويتين (healthy أو unhealthy).
- `docker compose logs -f api`: سجل المنصة والأخطاء.
- مراقبة خارجية مجانية (مثل UptimeRobot) على `https://noor.example.ly/api/health` تنبّهك إذا توقفت المنصة.

## 7) وصول إداري مؤقت لقاعدة البيانات

أضف مؤقتاً `ports: ["127.0.0.1:1433:1433"]` لخدمة `db`، ثم اتصل من جهازك عبر نفق SSH:
`ssh -L 1433:127.0.0.1:1433 user@server`. احذف السطر بعد الانتهاء.
