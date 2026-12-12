# Spec 0003 — Müşteri Kartları ve Sürümlü Teklif Hattı

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0003-plan.md`
- Self-critique: done

## Intent
Satış sorumlusu ve şirket sahibi, kurumlarının müşterilerini hafif kartlar olarak kaydedebilmeli, `TKF-YYYY-NNN` numaralı teklifler açabilmeli, müşteri geri bildirimi geldikçe eski sürümleri silmeden yeni revizyonlar (`R0`, `R1`, `R2`...) ekleyebilmeli ve teklifleri `KAZANILDI`, `KAYBEDİLDİ` (neden koduyla) veya `VAZGEÇİLDİ` olarak sonuçlandırabilmelidir. Açık tekliflerin toplam tutarı, yaşı ve kazanma oranı tek ekranda (Ekran 2 — Teklif Hattı) canlı görülebilmelidir. Tüm veriler kurum (`org_id`) bazında izole olmalı, revizyon zinciri ve durum geçişleri değiştirilemez (`EventLog`) biçimde saklanmalıdır. Kazanılan teklifin İş + Gelir Planı satırlarına dönüştürülmesi (Ekran 3) ve Excel içe aktarımı bu spec'in kapsamı dışındadır.

## Requirements
- `sahip` ve `satış` rolleri kendi kurumları içinde hafif müşteri kartları (unvan, isteğe bağlı iletişim bilgisi ve etiketler) oluşturabilir, listeleyebilir ve güncelleyebilir; tüm roller kendi kurumlarının müşterilerini görüntüleyebilir.
- `sahip` ve `satış` rolleri bir müşteriye bağlı yeni teklif (başlık, ilk tutar, kapsam notu, isteğe bağlı geçerlilik tarihi, sorumlu kullanıcı) oluşturabilir; sistem kurum + yıl bazında ardışık `TKF-YYYY-NNN` numarası atar, teklifi `TASLAK` durumunda açar ve ilk revizyonu `R0` olarak kaydeder.
- Açık durumdaki (`TASLAK`, `GÖNDERİLDİ`, `REVİZYONDA`) tekliflere yeni revizyon (`R1`, `R2`...) eklenebilir; yeni revizyon eklendiğinde teklif durumu `REVİZYONDA` olur. Önceki revizyonlar asla silinemez veya güncellenemez; teklifin geçerli tutarı daima son revizyonun tutarıdır.
- Teklif yaşam döngüsü geçişleri kurallı ilerler: `TASLAK → GÖNDERİLDİ | VAZGEÇİLDİ`, `GÖNDERİLDİ → REVİZYONDA | KAZANILDI | KAYBEDİLDİ | VAZGEÇİLDİ`, `REVİZYONDA → GÖNDERİLDİ | KAZANILDI | KAYBEDİLDİ | VAZGEÇİLDİ`. Kapanmış (`KAZANILDI`, `KAYBEDİLDİ`, `VAZGEÇİLDİ`) tekliflere revizyon eklenemez ve durumları değiştirilemez.
- Bir teklif `KAYBEDİLDİ` durumuna geçirilirken kayıp nedeni (`fiyat`, `rakip`, `zamanlama`, `diğer`) zorunludur; neden olmadan geçiş reddedilir.
- Her teklif oluşturma, revizyon ekleme ve durum geçişi aktör ve zaman bilgisiyle salt-ekleme olay günlüğüne (`EventLog`) kaydedilir.
- Teklif Hattı özeti; açık tekliflerin (`TASLAK`, `GÖNDERİLDİ`, `REVİZYONDA`) son revizyon tutarları toplamını, her açık teklifin oluşturma tarihinden bugüne gün cinsinden yaşını ve kazanma oranını (`KAZANILDI / (KAZANILDI + KAYBEDİLDİ)`, adet ve tutar bazında — `VAZGEÇİLDİ` paydaya girmez) canlı hesaplar; tüm tutarlar KDV hariç `decimal` hassasiyetinde tutulur.
- `finans` ve `görüntüleyici` rolleri müşteri ve teklif hattını salt okunur görüntüler; yazma girişimleri reddedilir (`403`).
- Başka bir kuruma ait müşteri, teklif veya revizyon kayıtlarına erişim/değiştirme denemesi varlık bilgisi sızdırmadan "bulunamadı" (`404`) olarak reddedilir.

## User experience
- **Flow:**
  1. Kullanıcı sol menüden **Teklif Hattı**'nı açar → üstte açık teklifler toplamı + kazanma oranı özeti, solda teklif tablosu, sağda seçili teklifin **Revizyon Geçmişi (`R0`, `R1`...)** görünür.
  2. `sahip` / `satış` kullanıcısı **Müşteriler** düğmesinden müşteri kartı ekleyebilir veya **+ Yeni Teklif** ile hızlı müşteri seçip/ekleyerek yeni `TKF-YYYY-NNN` teklifi açabilir.
  3. Tablodan bir teklif seçildiğinde sağ panelde salt-ekleme revizyon zinciri görüntülenir; teklif açıksa "+ Yeni Revizyon Ekle" ve durum geçiş düğmeleri (`Gönderildi`, `Kazanıldı`, `Kaybedildi` [neden seçimiyle], `Vazgeçildi`) sunulur.
- **States:**
  - *Loading:* Teklif hattı yüklenirken yükleniyor göstergesi görünür.
  - *Empty:* Kurumda hiç teklif yoksa boş durum kartı ve (yazma yetkisi varsa) ilk teklifi oluşturma çağrısı görünür.
  - *Success:* Özet başlık, durum/sorumlu filtreleri, teklif tablosu ve seçili teklifin revizyon geçmişi görünür.
  - *No permission (Read-only):* `finans` ve `görüntüleyici` rollerinde `+ Yeni Teklif`, `Müşteriler` yazma ve revizyon/durum aksiyonları gizlenir; salt okunur bilgi bandı gösterilir.
  - *Error:* Sunucu hatasında Türkçe `role="alert"` uyarısı ve "Tekrar dene" düğmesi görünür.
- **Design reference:** Etkileşimli mockup artifact'i: `spec-0003-quotes-pipeline-mockup.html` (v1, 2026-12-12) — `sirket-karnesi-domain-brief.pdf` (v1.0, §5 Ekran 2 — Teklif Hattı) görsel dili ve bilgi mimarisi referans alınarak üretilmiştir.
- **Accessibility:** Tablo satırları, filtreler, formlar ve durum düğmeleri klavye ile erişilebilir; tüm girdiler `<label>` taşır; hata ve salt okunur uyarıları `role="alert"` veya anlamlı başlıklarla duyurulur.

## Constraints & out of scope
- **Sensitive area:** `Tenant isolation (org_id)`, `Money`, `Append-only audit & history records` *(tüm kapılar — spec, plan, triyaj, ship — insanda kalır; tek-geçişli inceleme uygulanmaz)*.
- **Kapsam dışı:** Kazanılan teklifin İş (`Job`) ve Gelir Planı satırlarına dönüştürülmesi (Spec 0004), Excel içe aktarım, teklif PDF üretimi, CRM aktivite/iletişim geçmişi, çoklu para birimi.
- **Veri kuralları (`docs/conventions.md`):** Tüm tutarlar backend'de `decimal` / PostgreSQL'de `numeric(18,2)` (KDV hariç, `> 0`); zamanlar UTC `DateTimeOffset` + `TimeProvider`; `QuoteRevision` ve `EventLog` salt-ekleme.

## Acceptance criteria
- [x] AC-1 — `sahip` veya `satış` kullanıcısı müşteri kartı (unvan, iletişim, etiketler) oluşturup güncelleyebilir; geçersiz/boş unvan reddedilir (`400`); tüm roller kendi kurum müşterilerini listeleyebilir.
- [x] AC-2 — `sahip` veya `satış` kullanıcısı yeni teklif oluşturduğunda kurum+yıl bazlı benzersiz ve ardışık `TKF-YYYY-NNN` numarası atanır (sorumlu belirtilmezse mevcut kullanıcı atanır, başka kurumun kullanıcısı `404` döner), durum `TASLAK`, ilk sürüm `R0` olarak kaydedilir ve `EventLog` kaydı oluşur; sıfır veya negatif tutar reddedilir (`400`).
- [x] AC-3 — Açık teklife yeni revizyon eklendiğinde sürüm `R1`, `R2`... olarak artar, durum `REVİZYONDA` olur, eski revizyonlar değişmeden/silinmeden korunur ve `EventLog` kaydı yazılır; kapanmış teklife revizyon ekleme reddedilir (`409`).
- [x] AC-4 — Geçerli durum geçişleri (`TASLAK → GÖNDERİLDİ`, `GÖNDERİLDİ/REVİZYONDA → KAZANILDI | KAYBEDİLDİ | VAZGEÇİLDİ`) çalışır ve `EventLog`'a yazılır; kapanmış tekliften herhangi bir geçiş veya geçersiz geçiş reddedilir (`409`).
- [x] AC-5 — `KAYBEDİLDİ` geçişinde kayıp nedeni (`fiyat` / `rakip` / `zamanlama` / `diğer`) zorunludur; neden belirtilmeden yapılan geçiş reddedilir (`400`).
- [x] AC-6 — Teklif Hattı özeti; açık tekliflerin son revizyon tutarları toplamını (`decimal`), açık teklif yaşını (`TimeProvider` gün farkı) ve kazanma oranını (`KAZANILDI / (KAZANILDI + KAYBEDİLDİ)`, `VAZGEÇİLDİ` hariç, payda `0` iken `null`, adet ve tutar bazında) doğru hesaplar.
- [x] AC-7 — `finans` ve `görüntüleyici` rolleri müşteri ve teklif hattını okuyabilir (`200`), ancak müşteri/teklif/revizyon oluşturma veya durum güncelleme girişimleri reddedilir (`403`).
- [x] AC-8 — Kiracı izolasyonu: Kurum A kullanıcısı Kurum B'nin müşteri, teklif veya revizyonlarını listeleyemez, okuyamaz, değiştiremez ve Kurum B'nin müşterisiyle teklif açamaz (`404`, gerçek PostgreSQL 17 entegrasyon testiyle kanıtlanır).
- [x] AC-9 — Arayüzde Teklif Hattı ekranı *Loading*, *Empty*, *Error* ("Tekrar dene") ve *Success* (özet + tablo + seçili teklifin revizyon zinciri + yeni teklif/revizyon/durum akışı) durumlarını doğru gösterir.
- [x] AC-10 — Arayüzde `finans` ve `görüntüleyici` rolleri için Teklif Hattı salt okunur bilgi bandı gösterir ve yazma/düzenleme düğmelerini gizler.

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
| Fix rounds | 1 |
| Review findings: real / noise / deferred | 6 / 0 / 4 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |
