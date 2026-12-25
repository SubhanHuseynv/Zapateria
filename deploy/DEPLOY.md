# Zapateria: serverə yerləşdirmə

Quruluş: bir Ubuntu VPS-də üç konteyner. **Caddy** (HTTPS) → **web** (sayt) → **db** (PostgreSQL 18).

## 1. Hazırlıq
- VPS: Ubuntu 24.04, 2 GB və ya daha çox RAM. 80 və 443 portları açıq olmalıdır.
- Domen: DNS-də A yazısını serverin IP-sinə yönəldin. `www` istifadə edəcəksinizsə, onun üçün də A yazısı lazımdır.
- `deploy` qovluğunu git-ə əlavə edib push edin.

## 2. Serverdə
```bash
curl -fsSL https://get.docker.com | sh
git clone <repo ünvanı> zapateria
cd zapateria/deploy
cp .env.example .env
chmod 600 .env
openssl rand -hex 24      # nəticəni DB_PASSWORD-a yazın
nano .env                 # domen, admin e-poçtu və parolları doldurun
docker compose up -d --build
docker compose logs -f web
```
Cədvəllər və admin hesabı ilk açılışda avtomatik yaranır.

## 3. Yoxlama
- `https://DOMEN/health` 200 qaytarmalıdır.
- `/admin` ilə daxil olun, "İkiaddımlı giriş"i aktiv edin.
- Bir məhsula şəkil yükləyin, sınaq sifarişi verin.
- `docker compose up -d --build --force-recreate web` işlədin: şəkil yerində qalmalıdır.
- Admin → Parametrlər: telefon, WhatsApp, e-poçt və mətnləri mağazaya uyğun dəyişin.

## 4. Yeniləmə
```bash
cd zapateria/deploy && bash backup.sh && git pull && docker compose up -d --build
```

## 5. Backup
Hər gecə 03:00 üçün `crontab -e`:
```
0 3 * * * cd /root/zapateria/deploy && bash backup.sh >> backup.log 2>&1
```
`backups/` qovluğunu mütləq serverdən kənara da kopyalayın: server itsə, oradakı nüsxə də itir.

Bərpa (mövcud məlumatı əvəz edir):
```bash
docker compose stop web
docker compose exec -T db pg_restore -U zapateria -d zapateria --clean --if-exists --no-owner < backups/db-TARIX.dump
docker compose start web
docker compose exec -T web tar xz -C /app/wwwroot/assets < backups/images-TARIX.tgz
```

## Diqqət
- `docker compose down -v` bazanı və şəkilləri **silir**. Adi dayandırma: `docker compose down`.
- `DB_PASSWORD` və `ADMIN_PASSWORD` yalnız ilk açılışda tətbiq olunur. Sonradan `.env`-də dəyişmək onları dəyişmir: admin parolunu paneldən dəyişin.
- `SEED_DEMO=true` yalnız demo sayt üçündür.
- Sayt 400 qaytarırsa, domen `ALLOWED_HOSTS`-da yoxdur.
- Eyni serverdə ikinci mağaza üçün 80/443 portlarını tək ümumi Caddy tutmalıdır; bu fayllar bir mağaza üçündür.
