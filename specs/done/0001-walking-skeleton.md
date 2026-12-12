# Spec 0001 — Yürüyen İskelet (Walking Skeleton)

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0001-plan.md`
- Self-critique: done

## Intent
Şirket Karnesi ürününün ilk iş özellikleri yazılmadan önce; sunucu, veritabanı, kullanıcı arayüzü ve otomatik doğrulama hattının uçtan uca birlikte çalıştığını kanıtlayan en küçük çalışır dilimi kurmak istiyoruz. Geliştirici ve ürün sahibi tek bir komutla (`scripts/check`) hem hızlı hem tam doğrulamanın çalıştığını, mimari sınırların korunduğunu ve uygulamanın gerçek veritabanıyla konuşabildiğini görebilmelidir. Bu spec yalnızca iskeleti ve doğrulama sözleşmesini ayağa kaldırır; kimlik doğrulama, çok kiracılı veri izolasyonu veya teklif/iş/gelir/hedef iş mantığı bilinçli olarak kapsam dışındadır.

## Requirements
- Uygulama, kendi çalışma sağlığını ve veritabanı bağlantısının ayakta olup olmadığını dışarıya bildirebilmelidir.
- Veritabanına ulaşılamadığında sistem bu durumu açıkça sağlıksız olarak bildirmeli; bağlantı dizesi, parola veya iç hata ayrıntılarını asla açığa çıkarmamalıdır.
- Kullanıcı uygulamayı açtığında Şirket Karnesi'nin temel bilgi mimarisi kabuğunu (sol menüde ana bölümler: Karne, Teklif Hattı, İşler ve Gelir, Giderler, Hedefler, Ayarlar) ve sunucu/veritabanı bağlantı durumunu görebilmelidir.
- Sağlık durumu kontrolü sürerken yükleniyor durumu, sistem erişilemezken Türkçe hata mesajı ve yeniden deneme eylemi gösterilmelidir.
- Yasaklı katman bağımlılıkları (`docs/architecture.md`) otomatik olarak doğrulanabilir olmalıdır.
- Projenin tek doğrulama sözleşmesi (`scripts/check`) gerçek derleme, kod kalite/tip kontrolü, birim/bileşen testleri ve gerçek veritabanı entegrasyon testlerini çalıştırmalı; çalışma sonunda hiçbir artık süreç veya konteyner bırakmamalıdır.

## User experience
- **Flow:** Kullanıcı uygulamayı açar → ana kabuk ve Karne başlangıç görünümü yüklenir → uygulama arka planda sistem sağlık durumunu sorgular → sistem hazırsa "Sistem hazır" durumunu ve Karne boş başlangıç kabuğunu görür; erişilemezse Türkçe hata uyarısı ile "Tekrar dene" düğmesini görür.
- **States:**
  - *Loading:* Sağlık durumu sorgulanırken belirgin yükleniyor göstergesi görünür.
  - *Success (ready):* Ana gezinme menüsü (6 bölüm) ve "Sistem hazır" göstergesiyle boş Karne iskeleti görünür.
  - *Error:* Sunucu veya veritabanı erişilemez olduğunda Türkçe hata mesajı ve "Tekrar dene" düğmesi görünür.
  - *Empty / No permission:* Bu iskelette kullanıcı verisi ve kimlik doğrulama yoktur; boş başlangıç kabuğu *Success* durumunda gösterilir.
- **Design reference:** Etkileşimli mockup artifact'i: `spec-0001-walking-skeleton-mockup.html` (v1, 2026-12-12) — `sirket-karnesi-domain-brief.pdf` (v1.0, §5 Ekran 1 — Karne) görsel dili ve bilgi mimarisi referans alınarak üretilmiştir.
- **Accessibility:** Sol menü ve "Tekrar dene" düğmesi klavye ile (`Tab` / `Enter`) erişilebilir, anlamlı Türkçe etiketlere sahip, Karne dışındaki 5 pasif menü öğesi `aria-disabled="true"` taşır; durum değişiklikleri ekran okuyucu için `aria-live="polite"` ile duyurulur.

## Constraints & out of scope
- **Sensitive area:** none *(bu spec kimlik doğrulama, kiracı izolasyonu, para/karne hesabı veya salt-ekleme tarihçe kayıtlarına dokunmaz)*.
- **Kapsam dışı:** Kimlik doğrulama ve kullanıcı girişi (OAuth/parola), çok kiracılılık (`org_id`) tabloları ve filtreleri, Müşteri/Teklif/İş/Gelir Planı/Gider/Hedef iş mantığı ve veritabanı şemaları, Excel içe aktarım, haftalık karne e-postası, üretim dağıtım altyapısı.
- **Performans & hijyen:** Hızlı doğrulama profili (`--fast`) Docker gerektirmeden çalışmalıdır; her iki profil (`--fast` ve `full`) `scripts/residue` ile sıfır artık süreç bırakmalıdır.

## Acceptance criteria
- [x] AC-1 — Veritabanı erişilebilir olduğunda sağlık kontrolü başarılı yanıt döner ve hem servisin hem veritabanının sağlıklı olduğunu bildirir.
- [x] AC-2 — Veritabanı erişilemez olduğunda veya 3 saniye içinde yanıt vermediğinde sağlık kontrolü sağlıksız yanıt döner; yanıtta bağlantı dizesi, parola, SQL veya stack trace yer almaz.
- [x] AC-3 — Kullanıcı uygulamayı açtığında Şirket Karnesi ana gezinme kabuğu (Karne aktif; Teklif Hattı, İşler ve Gelir, Giderler, Hedefler, Ayarlar `aria-disabled="true"` / "Yakında" pasif) ve "Sistem hazır" durumu görüntülenir.
- [x] AC-4 — Sağlık durumu sorgusu tamamlanmadan önce arayüzde yükleniyor durumu gösterilir.
- [x] AC-5 — Sağlık kontrolü başarısız olduğunda veya sunucuya ulaşılamadığında arayüzde Türkçe hata mesajı ve "Tekrar dene" düğmesi görünür; düğmeye tıklandığında sorgu yeniden tetiklenir.
- [x] AC-6 — Mimari testler, `Scorecard.Domain` katmanının hiçbir üst katmana veya framework'e bağımlı olmadığını ve `Scorecard.Application` katmanının `Infrastructure`/`Api` katmanlarına bağımlı olmadığını doğrular.
- [x] AC-7 — `scripts/check --fast` (Docker'sız) ve `scripts/check` (tam profil, gerçek PostgreSQL entegrasyon testi dahil) yeşil geçer, her iki profilde `scripts/residue` temiz sonuç (`clean`) üretir ve `.github/workflows/check.yml` gerekli `.NET 10` / `Node 24` / `pnpm` adımlarıyla tam profili çalıştırır.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 1 |
| Fix rounds | 0 |
| Review findings: real / noise / deferred | 0 / 0 / 0 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |
