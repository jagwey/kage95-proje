# KAGE95 Manga

KAGE95, **React 19 + TypeScript + Vite** arayüzü ve **ASP.NET Core 10 + Entity Framework Core 10 + MySQL 8.4** backend’i ile hazırlanmış tam yığın (full-stack) bir manga okuma ve topluluk platformudur.

## Özellikler

- **Katalog & Okuyucu:** Tür filtreleme, arama, sıralama, dikey (Webtoon) ve tek sayfa bölüm okuyucu.
- **Hesap & Güvenlik:** Tuzlu BouncyCastle Scrypt (`N=131072, r=8, p=1`) parola özeti, SHA-256 hash’li `HttpOnly` oturum çerezi (`kage95_session`), aynı tarayıcıda **çoklu hesap değiştirici** (`kage95_accounts` + `GET /api/auth/accounts`, `POST /api/auth/switch`) ve **sekme başına bağımsız oturum** (`Authorization: Bearer` + `sessionStorage`), `X-Kage95: 1` CSRF koruması ve RBAC (`user`, `author`, `moderator`, `admin`).
- **Topluluk & Etkileşim:** Favoriler, okuma listesi, 1–10 puanlama, spoiler (`||...||`) destekli yanıtlı yorumlar, yorum beğenme, bildirimler, puan/seviye/rozet sistemi ve liderlik tablosu.
- **Sosyal:** Arkadaşlık istekleri, engelleme, gerçek zamanlıya yakın DM sohbet ve manga paylaşımı.
- **Admin & Moderasyon Paneli:** Kapak/sayfa görseli yükleme (`POST /api/admin/upload`), manga/bölüm CRUD, kullanıcı rol/puan/ban/mute yönetimi ve `audit_logs` denetim kaydı.
- **API Dokümantasyonu:** `/swagger` altında yerleşik OpenAPI / Swagger UI.

## Yerelde Çalıştırma

### Gereksinimler
- Node.js 22.12+
- .NET 10 SDK
- MySQL 8.4 (yerel kurulum veya Docker)

### Hızlı Kurulum

1. `.env.example` dosyasını `.env` olarak kopyala ve MySQL bağlantı bilgilerini doldur:
   ```sh
   cp .env.example .env
   ```
2. Frontend bağımlılıklarını kur:
   ```sh
   npm ci
   ```
3. Backend’i başlat (EF Core başlangıçta **24 MySQL uygulama tablosunu** otomatik migrate eder ve `shared/mangas.json` ile başlangıç kataloğunu yükler):
   ```sh
   npm run start
   ```
4. İkinci terminalde Vite geliştirme sunucusunu başlat:
   ```sh
   npm run dev
   ```
   - Uygulama: `http://127.0.0.1:5173`
   - Swagger API: `http://127.0.0.1:3001/swagger`
   - Sağlık kontrolü: `http://127.0.0.1:3001/healthz`

*(Alternatif olarak `./kage95-baslat.sh` tek tıkla Docker MySQL 8.4 + API + Frontend servislerini birlikte başlatır.)*

## Mimari & Klasör Yapısı

| Yol | Görevi |
| --- | --- |
| `src/` | React 19 + TypeScript SPA bileşenleri (`App`, `Admin`, `Reader`, `Discussion`, `Community`, `Profile`, `Leaderboard`, `NotificationsBell`, `api.ts`) |
| `server-dotnet/Kage95.Api/Controllers/` | 9 REST API denetleyicisi (56 endpoint: `Auth`, `Catalog`, `Chapters`, `ReadingList`, `Profile`, `Leaderboard`, `Notifications`, `Social`, `Admin`) |
| `server-dotnet/Kage95.Api/Data/` | `Kage95DbContext`, 16 MySQL tablosunun EF Core varlıkları, migration’lar ve `CatalogSeeder` |
| `server-dotnet/Kage95.Api/Middleware/` | Hata yakalama, güvenlik başlıkları, `X-Kage95: 1` CSRF kontrolü ve oturum çözümleme |
| `server-dotnet/Kage95.Api/Services/` | `PasswordService` (Scrypt), `PointsService`, `EngagementService`, `AppPaths` |
| `server-dotnet/Kage95.Tests/` | Birim ve entegrasyon testleri (`dotnet test`) |
| `shared/mangas.json` | Başlangıç katalog verisi |
| `Dockerfile` & `railway.toml` | Çok aşamalı Docker (Node 22 + .NET 10) ve Railway dağıtım yapılandırması |

## Testler

```sh
DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE=false dotnet test server-dotnet/Kage95.Tests/Kage95.Tests.csproj
```

## Üretim & Dağıtım

`Dockerfile` önce React uygulamasını (`npm run build`) derler, ardından `Kage95.Api` uygulamasını yayınlar ve tek konteynerde hem statik arayüzü hem API’yi sunar (`railway.toml` ile Railway uyumlu). GitHub Actions üzerindeki [`.github/workflows/deploy.yml`](.github/workflows/deploy.yml) dosyası, gerçek backend’siz statik katalog önizlemesi ile kafa karışıklığı olmaması için otomatik push’tan çıkarılmıştır ve yalnızca elle (`workflow_dispatch`) çalıştırılabilir.
