# Conventions

## Language
- Chat language (interviews, sessions): Turkish (`tr`)
- Document language (docs/, specs, plans, ADRs, review and verify reports): Turkish (`tr`)
- Always English (protocol, not prose): ANEW core files, template headings and field labels,
  `Status:` values (Draft / Approved / In progress / Shipped), `Approved by / on:`, `Source:`.
- Code identifiers, branch names, commit messages: English (domain sözlüğü: `docs/domain.md` §Ubiquitous language). UI metinleri ve kullanıcı hata mesajları Türkçe.
- Agent messages (handoff summaries, refusals, `Next:` lines): Turkish (`tr`); command names, file
  paths and protocol fields verbatim.

## Language & framework versions
- **Backend:** .NET 10 (LTS) · C# 14 · ASP.NET Core 10 · EF Core 10 · Npgsql 10 · ClosedXML
- **Database:** PostgreSQL 17
- **Frontend:** React 19 · TypeScript 5.x (`strict: true`) · Vite · Tailwind CSS · Node.js 24 LTS · pnpm

## Naming
- **C#:** Standart Microsoft kuralları — sınıflar/metotlar/özellikler `PascalCase`, yerel değişkenler ve parametreler `camelCase`, arayüzler `I` önekiyle (`ITenantContext`), asenkron metotlar `Async` sonekiyle.
- **TypeScript / React:** Bileşen dosyaları `PascalCase.tsx`, yardımcı/hook dosyaları `camelCase.ts` (`useScorecard.ts`), özellik klasörleri `kebab-case` (`revenue-lines`).
- **Veritabanı (PostgreSQL):** `snake_case` tablo ve sütun adları (EF Core naming convention veya açık eşleme ile).
- **Testler:** `<SınıfVeyaÖzellik>Tests.cs` (`Method_Scenario_ExpectedOutcome`); frontend'de `<Component>.test.tsx`.
- **Dallar ve commit'ler:** `docs/git.md` kurallarına uyulur.

## Error handling
- **Beklenen iş kuralı hataları:** `Result` / `Result<T>` dönüş tipi ile modellenir; akış kontrolü için exception fırlatılmaz.
- **HTTP hata yanıtları:** Tüm API hataları **RFC 9457 `ProblemDetails`** biçiminde döner (`400` doğrulama, `401` kimliksiz, `403` yetkisiz, `404` bulunamadı, `409` durum çakışması).
- **Kiracı gizliliği:** Başka bir kuruma ait kayda erişim denemesi varlık bilgisini sızdırmamak için `403` değil **`404`** döner.
- **Sızıntı yasağı:** Stack trace, SQL metni, iç istisna detayı ve sır değerleri hiçbir ortamda kullanıcı yanıtına sızdırılmaz; iç detaylar yapısal loga (structured logging) yazılır.

## Data rules
- **Para:** Asla `float` veya `double` kullanılmaz. Backend'de `decimal`, PostgreSQL'de `numeric(18,2)`. v1'de girişler varsayılan olarak kuruşsuzdur; N eşit taksit bölünmesinde oluşan küsurat farkı **son taksite** eklenir (toplam = sözleşme tutarı). Frontend finansal toplama/yuvarlama yapmaz, yalnızca backend değerlerini biçimlendirir.
- **Tarih ve zaman:** Dönemler `YYYY-MM` değer nesnesi (`Period`), tarihler `DateOnly`, olay zaman damgaları UTC `DateTimeOffset` (`timestamptz`). Doğrudan `DateTime.UtcNow` / `DateTimeOffset.UtcNow` kullanılmaz; her yerde .NET yerleşik **`TimeProvider`** enjekte edilir.
- **Kimlikler:** İç birincil anahtarlar `Guid` (`Guid.CreateVersion7()`). Görünen iş kodları (`TKF-YYYY-NNN`, `İŞ-NNN`) kurum (`org_id`) bazlı ardışık sayaçla üretilir.
- **Hesaplanan alanlar:** `GECİKTİ` ve Karne özetleri veritabanında saklanmaz; her zaman sorguyla hesaplanır.

## Known traps
- EF Core `IgnoreQueryFilters()` yalnızca sistem/kimlik akışlarında ve gerekçeli yorumla kullanılmalıdır — aksi hâlde `org_id` kiracı izolasyonu delinir — from bootstrap.
- EF Core para sütunlarında açıkça `HasPrecision(18, 2)` tanımlanmalıdır — aksi hâlde varsayılan hassasiyet uyarısı veya sessiz kırpma oluşur — from bootstrap.
- Npgsql `DateTime` (`Kind=Unspecified`) kabul etmez — her zaman `DateOnly` veya UTC `DateTimeOffset` kullanın — from bootstrap.
- JavaScript `number` ile para toplama/bölme kayan nokta hatası üretir — tüm para aritmetiği backend `decimal` katmanında yapılır, frontend yalnız biçimlendirir — from bootstrap.
- ASP.NET Core `System.Text.Json` C# enum'larını varsayılan olarak sayı serileştirir — `Program.cs` içinde `JsonStringEnumConverter` kayıtlıdır ve yeni enum taşıyan API sözleşmeleri entegrasyon testinde ham JSON string olarak doğrulanmalıdır — from fix/enum-json-string-serialization.

## Enforced by tooling
- **Backend (yürüyen iskelet ile etkinleştirilir):** C# nullable reference types (`<Nullable>enable</Nullable>`), uyarıları hata sayma (`<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`), `.editorconfig` + `dotnet format --verify-no-changes`.
- **Frontend (yürüyen iskelet ile etkinleştirilir):** TypeScript `strict: true` (`tsc --noEmit`), ESLint ve Prettier kontrolü.
- **Tüm kontroller:** `scripts/check` içinde tek sözleşme altında koşar.

## UI Mockups (Spec aşaması kuralı)
- Kullanıcı arayüzü içeren **her spec** için ANALYZE aşamasında, [sirket-karnesi-domain-brief.pdf](../sirket-karnesi-domain-brief.pdf) içindeki görsel örneklere ve bilgi mimarisine sadık etkileşimli bir **HTML mockup artifact'i** (`generative_ui` — Antigravity etkileşimli artifact) üretilir.
- Mockup, spec'te tanımlı tüm UI durumlarını (*Loading*, *Success*, *Empty*, *Error*, *No permission* vb.) etkileşimli olarak incelemeye olanak tanır.
- Spec dosyasındaki `User experience → Design reference` satırı üretilen mockup artifact'ini (dosya adı, sürüm ve tarih) açıkça referans gösterir; mockup dosyası repo içine kopyalanmaz (`docs/testing.md` Evidence policy).
