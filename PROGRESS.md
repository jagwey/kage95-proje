# KAGE95 Manga — Proje Durumu & Sunum Özeti (`PROGRESS.md`)

> Okul bilgisayarından veya başka bir cihazdan projeyi açtığında kaldığımız yeri, mimariyi, veritabanı yapısını, sunum dosyalarını ve canlı demo adımlarını tek bakışta görmek için hazırlanmıştır.

**Son Güncelleme:** 23 Aralık 2026  
**Depo:** `https://github.com/jagwey/kage95-proje` (`main`)  
**Google Drive Sunum Klasörü (`jagweyy@gmail.com`):** https://drive.google.com/drive/folders/1hYJVfRNb1yeKsb0Y9HnxwAL_mGM14rC-

---

## 1. Güncel Teknoloji Yığını & Mimari

| Katman | Teknoloji | Klasör | Görevi |
| --- | --- | --- | --- |
| **Frontend (SPA)** | React 19 + TypeScript 5.9 + Vite 8 + Lucide Icons | `src/` | Katalog, arama/filtreleme, okuyucu, yorum/puan, sosyal sohbet, profil, liderlik, admin paneli |
| **Backend (REST API)** | ASP.NET Core 10 (`net10.0`) + EF Core 10 + Swashbuckle (Swagger) | `server-dotnet/Kage95.Api/` | 9 Controller, 56 endpoint, middleware güvenliği, görsel yükleme, iş mantığı |
| **Veritabanı** | MySQL 8.4 (`utf8mb4`) | Docker (`kage95-mysql`) | 16 ilişkisel tablo, EF Core Migrations & `CatalogSeeder` |
| **Güvenlik** | BouncyCastle Scrypt (`N=131072, r=8, p=1`), SHA-256 `HttpOnly` çerez, `X-Kage95: 1` CSRF, RBAC (`user`/`moderator`/`admin`) | `Services/PasswordService.cs`, `Middleware/SecurityMiddleware.cs` | Parola özetleme, 7 günlük oturum yönetimi, yetki ve hız sınırlama |
| **Test & Paketleme** | xUnit (`Kage95.Tests`), Docker Multi-Stage, Railway | `server-dotnet/Kage95.Tests/`, `Dockerfile`, `railway.toml` | Otomatik birim/entegrasyon testleri ve üretime hazır konteynerleme |

### Önemli Mimari Notlar
- **Temizlik (`9f04337`):** İlk sürümden kalma eski Node.js/Express `server/` klasörü, eski Windows `.vscode/` deploy scriptleri, `package.json`'daki 77 kullanılmayan npm paketi ve `main`'e birleştirilmiş eski `feature/kage95-mysql-social` dalı kaldırıldı. `README.md` ASP.NET Core 10 + MySQL mimarisine göre güncellendi.
- **Doğrulanan Test Sonuçları:**
  - `npm run build` (`tsc -b && vite build`): **Başarılı (0 hata)**, `npm audit`: **0 güvenlik açığı**
  - `DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE=false dotnet test server-dotnet/Kage95.Tests/Kage95.Tests.csproj`: **14 / 14 başarılı (0 hata, 0 uyarı)** *(Linux `inotify` limitini aşmamak için `RELOADCONFIGONCHANGE=false` önerilir)*
- **Canlı Görsel Depolama:** Yüklenen kapak ve bölüm görselleri sunucu diskinde `uploads/` klasörüne (`UPLOADS_DIR` ile özelleştirilebilir, Docker'da `/data/uploads`) kaydedilir; MySQL `mangas.cover` sütununda yalnızca göreli URL yolu (`/uploads/<guid>.ext`) saklanır (BLOB kullanılmaz).

---

## 2. Veritabanı Özeti (MySQL 8.4 — 16 Tablo)

- **7 Çekirdek Tablo (ER Sayfa 1):**
  - `users` (`PK: id`, `UQ: username`, `UQ: email`), `mangas` (`PK: id`, `genres: JSON`), `chapters` (`PK: id`, `FK: manga_id`, `UQ: (manga_id, chapter_number)`), `chapter_pages` (`PK: id`, `FK: chapter_id`, `UQ: (chapter_id, page_number)`)
  - Etkileşim & Köprüler: `favorites` (`CPK: user_id, manga_id`), `ratings` (`CPK: manga_id, user_id`, `score: 1–10`), `comments` (`PK: id`, `FK: user_id`, `FK: manga_id`, opsiyonel `FK: chapter_id`, Self-FK `parent_id`)
- **9 Sosyal, Güvenlik ve Yönetim Tablosu (ER Sayfa 2):**
  - Güvenlik & Bildirim & Denetim: `sessions` (`PK: token_hash BINARY(32)`), `notifications` (`PK: id`), `audit_logs` (`PK: id`, `FK: actor_id` **`ON DELETE SET NULL`**)
  - Sosyal & Oyunlaştırma: `friendships` (`CPK: user_low, user_high`, kanonik `user_low < user_high`), `messages` (`PK: id`, Bileşik `FK: (user_low, user_high)`, opsiyonel `FK: manga_id` **`ON DELETE SET NULL`**), `reading_lists` (`CPK: user_id, manga_id`), `point_records` (`PK: id`), `user_badges` (`CPK: user_id, badge_code`), `comment_likes` (`CPK: comment_id, user_id`)
- **Bütünlük & Normalizasyon:** Toplam **23 yabancı anahtar** (**21 `ON DELETE CASCADE`**, **2 `ON DELETE SET NULL`**), **6 bileşik birincil anahtar**. Şema genel olarak 3NF uyumludur; `mangas.genres` JSON alanı ve `audit_logs.actor_username` kasıtlı pratik ödünleşmelerdir.

---

## 3. Sunum & Dokümantasyon Paketi (Google Drive)

Tüm sunum dosyaları **`jagweyy@gmail.com`** Google Drive hesabındaki **`KAGE95-SUNUM`** klasöründe hazırdır:  
https://drive.google.com/drive/folders/1hYJVfRNb1yeKsb0Y9HnxwAL_mGM14rC-

- **Sunum Cep Rehberi & Türkçe Okunuşlar (5 sayfa, telefondan okumaya uygun):** `KAGE95_Sunum_Cep_Rehberi_ve_Okunuslar.pdf` — [Doğrudan Drive linki](https://drive.google.com/file/d/1wLL1NQF73U-AfiJ4bpNGXsQS8QBIA7Tm/view)
- **Sunum (16 slayt, 16:9, konuşmacı notlu, Slayt 10 yeni sade ER ile güncel):** `KAGE95_Sunum.pptx` & `KAGE95_Sunum.pdf`
- **Teknik Dokümantasyon (21 sayfa, diyagram + ekran görüntüsü gömülü):** `KAGE95_Teknik_Dokumantasyon.pdf` & `KAGE95_Teknik_Dokumantasyon.docx`
- **Sade Açık-Tema ER Diyagramları (2 sayfa, sıfır çizgi kesişimi):** `KAGE95_ER_Diyagramlari.pdf`
- **API & Demo & Çalışma Notları:** `KAGE95_API_Dokumantasyonu.pdf`, `KAGE95_Canli_Demo_Rehberi.pdf`, `KAGE95_ER_ve_Mimari_Ogrenme_Notlari.pdf`, `KAGE95_Konusma_Metni_ve_Soru_Cevap.pdf`, `kage95_demo_sorgulari.sql`, `README.md`
- **Alt Klasörler:** `Diyagramlar/` (8 yüksek çözünürlüklü PNG) ve `Ekran-Goruntuleri/` (5 gerçek uygulama PNG'si)

---

## 4. Okul / Başka Bilgisayarda Hızlı Kurulum

```sh
# 1. Depoyu klonla
git clone https://github.com/jagwey/kage95-proje.git
cd kage95-proje

# 2. Yerel ortam değişkenlerini oluştur (DB_PASSWORD için güçlü bir yerel parola belirle)
cp .env.example .env

# 3. MySQL 8.4 başlat (Docker örneği)
docker run -d --name kage95-mysql --restart unless-stopped \
  -p 127.0.0.1:3306:3306 -v kage95_mysql_data:/var/lib/mysql \
  -e MYSQL_ROOT_PASSWORD="YEREL_ROOT_PAROLASI" \
  -e MYSQL_DATABASE=kage95 -e MYSQL_USER=kage95 -e MYSQL_PASSWORD="YEREL_DB_PAROLASI" \
  mysql:8.4 --character-set-server=utf8mb4 --collation-server=utf8mb4_0900_ai_ci

# 4. Bağımlılıkları kur ve servisleri ayrı terminallerde başlat
npm ci
npm run start     # ASP.NET Core 10 API -> http://127.0.0.1:3001 (Swagger: /swagger)
npm run dev       # React + Vite       -> http://127.0.0.1:5173
```

- Backend açılışta `db.Database.MigrateAsync()` ile **16 MySQL tablosunu otomatik oluşturur** ve `shared/mangas.json` ile başlangıç kataloğunu yükler.
- Varsayılan yönetici kullanıcı adı `appsettings.json` içindeki `Kage95:SeedAdminUsername` (`jagwey`) değeridir; bu kullanıcı adı kayıt olduğunda başlangıçta otomatik `admin` rolüne yükseltilir.
- **DBeaver bağlantısı:** Host `127.0.0.1`, Port `3306`, Database `kage95`, User `kage95`, Password `.env` içindeki `DB_PASSWORD` (MySQL 8.4 için Driver Properties: `allowPublicKeyRetrieval=true`, `useSSL=false`). Tablolar **`Databases → kage95 → Tables`** altındadır.

---

## 5. Canlı Demo Akışı (Yeni Manga Ekleme — 6 Adım)

1. `http://127.0.0.1:5173` adresini aç, `admin` hesabıyla giriş yapıp **Admin Paneli → Mangalar** sekmesine geç.
2. Tarayıcıda **`F12 → Network → Fetch/XHR`** filtresini aç.
3. **Kapak yükle** ile görsel seç → `POST /api/admin/upload` (`multipart/form-data`) çalışır, dosya sunucu diskinde `uploads/<guid>.ext` olarak kaydedilir ve `{"url": "/uploads/..."}` döner.
4. Formu doldurup **Kaydet**'e bas → `POST /api/admin/mangas` (JSON + `cover` URL + `X-Kage95: 1`) gönderilir, EF Core `mangas` ve `audit_logs` tablolarına yazar (`201 Created`).
5. DBeaver'da `SELECT id, title, cover, created_at FROM mangas ORDER BY id DESC LIMIT 5;` çalıştırarak **`cover` sütununda görselin kendisinin değil sadece URL yolunun** tutulduğunu göster.
6. Arayüze dönüp **`F5`** (sayfayı yenile) yaparak kaydın kalıcı olduğunu kanıtla.

---

## 6. Bilinen Eksikler & Sonraki Geliştirmeler

- Dosya yüklemede şu an uzantı ve boyut kontrolü yapılıyor; ileride **magic-byte / içerik doğrulaması** eklenmeli.
- `RateLimiter` global sabit pencereli; üretimde **IP bazlı bölümleme (partitioning)** ve `AdminController`/`ProfileController` uçlarına da limit eklenmeli.
- DM sohbet ve bildirimler şu an polling kullanıyor (4 sn / 20 sn); ölçeklenmede **SignalR / WebSocket** tercih edilmeli.
- Görseller yerel diskte duruyor; yatay ölçekleme için **S3 / Cloudflare R2** nesne depolamaya taşınmalı.
- Süresi dolan `sessions` satırlarını periyodik temizleyen arka plan görevi (`IHostedService`) eklenmeli.
- Katı 1NF için `mangas.genres` JSON sütunu ileride `genres` + `manga_genres` tablolarına ayrıştırılabilir.
