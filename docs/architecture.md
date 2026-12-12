# Architecture

## System overview
**Şirket Karnesi (Company Scorecard)**, 5–100 kişilik KOBİ'ler için geliştirilen çok kiracılı bir SaaS yönetim karnesidir. Sistem tek bir monorepo içinde iki ana parçadan oluşur: `backend/` (.NET 10 LTS, ASP.NET Core, EF Core 10, PostgreSQL 17) ve `frontend/` (React 19, TypeScript, Vite, Tailwind CSS).

Backend **Modüler Monolit (4 katmanlı temiz mimari)** stiliyle kurulur. Mikroservis yerine modüler monolit seçilmiştir; çünkü v1 ölçeğinde (kurum başı ≤10 kullanıcı, ≤2.000 teklif/yıl) tek dağıtım ve tek PostgreSQL veritabanı işlemsel tutarlılığı (teklif → iş → gelir planı zinciri) ve karne sorgularının basitliğini garanti eder.

## Modules / components and ownership

| Module | Single responsibility | Owns |
|---|---|---|
| `backend/src/Scorecard.Domain` | Saf iş kuralları, değer nesneleri (`Money`, `Period`) ve durum makineleri | `Organization`, `User`, `Customer`, `Quote`, `QuoteRevision`, `Job`, `RevenueLine`, `Expense`, `Target`, `EventLog` alan modelleri |
| `backend/src/Scorecard.Application` | Kullanım senaryoları, doğrulama, yetki kontrolleri, karne sorgu sözleşmeleri | Use-case handler'ları, DTO'lar, `ITenantContext`, `IEmailSender`, Excel içe aktarım sözleşmeleri |
| `backend/src/Scorecard.Infrastructure` | Veritabanı erişimi, kiracı filtresi, kimlik/OAuth, Excel okuma, e-posta ve arka plan işleri | EF Core `DbContext`, Npgsql migration'ları, ClosedXML adaptörü, haftalık karne `IHostedService` |
| `backend/src/Scorecard.Api` | HTTP yüzeyi, yönlendirme, middleware, RFC 9457 hata eşleme ve DI bağlama | `/api/v1/*` Minimal API uçları (`Auth`, `Customers`, `Quotes`, `Jobs`, `RevenueLines`, `Expenses`, `Targets`, `Scorecard`, `Imports`) |
| `frontend/src/features/*` | 5 ana ekran ve destek akışları (`scorecard`, `quotes`, `jobs`, `expenses`, `targets`, `customers`, `auth`, `imports`) | Ekran durumu, form doğrulaması, kullanıcı etkileşimi |
| `frontend/src/shared/*` | Ortak UI bileşenleri, API istemcisi, para/tarih biçimlendiriciler | Tasarım sistemi bileşenleri, HTTP istemcisi, ortak tipler |

## Communication rules
- **Frontend ↔ Backend:** Yalnızca versiyonlu JSON REST API (`/api/v1/...`) üzerinden iletişim kurulur. Oturum `HttpOnly` cookie ile taşınır; frontend veritabanına veya iç servislere doğrudan erişemez.
- **Katmanlar arası (Backend):** `Api` → `Application` → `Domain` yönünde senkron çağrılar yapılır. `Infrastructure`, `Application`'da tanımlı arayüzleri uygular (Dependency Inversion).
- **Arka plan işleri:** Haftalık karne e-posta özeti v1'de harici kuyruk olmadan `Infrastructure` içindeki `IHostedService` ile çalışır.
- **Karne görünümü:** Karne sayıları ayrı bir özet tablosundan değil, doğrudan `RevenueLine`, `Expense`, `Quote` ve `Target` kayıtları üzerinden hesaplanan sorgularla üretilir.

## Forbidden dependencies (make them testable)
- `Scorecard.Domain` hiçbir çerçeveye (EF Core, ASP.NET Core, Npgsql, ClosedXML) ve üst katmanlara (`Application`, `Infrastructure`, `Api`) bağımlı olamaz.
- `Scorecard.Application`, `Scorecard.Infrastructure` veya `Scorecard.Api` projelerine referans veremez.
- `Scorecard.Api` içinde iş kuralı yazılamaz ve `DbContext` doğrudan sorgulanamaz; `Api`, `Infrastructure`'a yalnızca başlangıçta DI kaydı için bağlanır.
- `frontend/src/features/<A>` başka bir `frontend/src/features/<B>` klasörünün iç dosyalarını doğrudan import edemez; paylaşılan her şey `frontend/src/shared/` altında yer alır.
- Hiçbir uygulama katmanı `org_id` bilgisini istemci gövdesinden veya query parametresinden güvenerek alamaz; kiracı kimliği yalnızca `ITenantContext` üzerinden okunur.

## Deliberately out of scope
- **CRM özellikleri:** Müşteri iletişim geçmişi, aktivite/görev takibi, pazarlama otomasyonu.
- **Muhasebe programı özellikleri:** E-fatura, KDV hesabı, resmi defter, v1'de Paraşüt/Logo entegrasyonu (v2).
- **Çoklu para birimi, teklif PDF üretimi, dışa açık API, SSO** (v2/v3).
- **On-prem kurulum:** Yalnızca çok kiracılı bulut SaaS.
- **Mobil veri girişi:** v1'de yalnızca Karne ekranı mobil uyumludur (responsive); veri giriş ekranları masaüstü odaklıdır.
