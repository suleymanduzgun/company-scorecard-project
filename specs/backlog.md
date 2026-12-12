# Backlog — deferred findings

Findings triaged as **defer**: real, but fixed later by decision (`workflows/feature-development.md`,
step 7) — a human's, or `auto` by the Approvals rule (a Low/Info finding still reported after
fix-2 lands here with `Deferred by: auto`). Nothing lands here without that decision; noise is rejected in the triage record, not parked here.

- A criterion moved out at the ship gate (R-08, `→ moved to B-<n>`) lands here too, by the
  human's ship decision; the entry names the spec and criterion.
- One entry per finding, newest last. Delete the entry in the commit of the work that closes it.
- An entry that grows into new behavior becomes a spec (`specs/active/`), not a fix.

<!-- Format (labels stay English):
- **B-<n>** — <finding, one line> — Source: spec <NNNN>, review round <n> (<file:line>) — Severity: <…>
  — Recommendation: <the reviewer's action> — Deferred by: <name, or auto>, <YYYY-MM-DD>, <why>
  A decision deferred at bootstrap (its REPORT) uses Source: bootstrap <YYYY-MM-DD>.
-->

- **B-1** — Tahakkuk (hak ediş) esası parametresi değerlendirmesi — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: Pilot geri bildirimine göre v2'de kurum bazlı nakit/tahakkuk seçeneği için ayrı spec aç — Deferred by: Süleyman DÜZGÜN, 2026-12-12, v1 yalnızca nakit esası (tahsilat) ile başlayacak.
- **B-2** — Ay kapanışı kilitleme (dönem kilidi) özelliği — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: Pilot kullanım sonrası geçmiş ay kilidi gerekirse v2'de spec aç — Deferred by: Süleyman DÜZGÜN, 2026-12-12, v1'de serbest düzenleme + EventLog izi yeterli.
- **B-3** — Ek hedef metrikleri (yeni iş sayısı, marj, tahsilat oranı) — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: v1 sonrası v2/v3 yol haritasında ayrı spec ile ele al — Deferred by: Süleyman DÜZGÜN, 2026-12-12, v1 hedef metriği yalnızca tahsil edilen gelir.
- **B-4** — KDV/brüt tutar gösterim tercihi — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: Pilot KOBİ'lerden güçlü talep gelirse v2'de gösterim parametresi olarak değerlendir — Deferred by: Süleyman DÜZGÜN, 2026-12-12, v1'de tüm tutarlar KDV hariç sabit.
- **B-5** — SaaS fiyatlama modeli (kurum başı sabit vs kullanıcı başı) — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: Satış/ürün kararı netleştiğinde abonelik/faturalama spec'ine girdi yap — Deferred by: Süleyman DÜZGÜN, 2026-12-12, teknik v1 alan kuralları kapsamı dışında.
- **B-6** — Rol değişikliğinde aktif oturum çerezinin anında yenilenmesi (`OnValidatePrincipal` / güvenlik damgası) — Source: spec 0002, review round 1 (`backend/src/Scorecard.Api/Program.cs:17-39`) — Severity: Low — Recommendation: Cookie `OnValidatePrincipal` ile güncel rol/güvenlik damgası doğrulaması ekle — Deferred by: Süleyman DÜZGÜN, 2026-12-12, Spec 0002 kapsamı dışında güvenlik sertleştirmesi.
- **B-7** — `Program.cs` başlangıç migrasyon çağrısını `Scorecard.Infrastructure` uzantı metoduna taşı — Source: spec 0002, review round 1 (`backend/src/Scorecard.Api/Program.cs:48-51`) — Severity: Info — Recommendation: `MigrateScorecardDatabaseAsync` uzantısını `DependencyInjection.cs` içine taşı — Deferred by: Süleyman DÜZGÜN, 2026-12-12, davranış/güvenlik etkisi olmayan temizlik notu.
