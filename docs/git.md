# Git

## Branching
- Varsayılan dal: `main`. Doğrudan commit yasaktır; her değişiklik kendi dalından PR ile birleştirilir.
- `feat/<spec-no>-<short-name>` (veya `feature/<spec-no>-<short-name>`) — **spec olmadan özellik dalı açılmaz.** CHANGE şeridi mini-spec'leri de bu kurala tabidir.
- Refaktörler: `refactor/<spec-no>-<short-name>` (Changed behavior = none mini-spec ile).
- Hata düzeltmeleri: `fix/<report-id>-<short-name>`; olay müdahalesi: `incident/<date>-<short-name>`; önemsiz değişiklikler: `trivial/<short-name>`.
- Bootstrap ve bakım işleri: `chore/<short-name>` (ör. `chore/bootstrap`).

## Commits
- Conventional Commits + plan referansı: `feat(quotes): revision endpoint [plan 0001/3]`.
  İnceleme düzeltmeleri adım yerine tur numarasını taşır:
  `fix(quotes): handle empty revision note [plan 0001/fix-2]` — inceleyici turları buradan sayar (3. tur sonrası R-06).
- Ajan commit'leri aynı standarda uyar; onaylı plan kendi `[plan NNNN/n]` ve `[plan NNNN/fix-k]` commit'lerini, ship onayı da ship commit'ini kapsar.
- Commit veya push kapısını yalnızca `./scripts/check`'in kendi çıkış kodu belirler. Çıktıyı `grep` vb. bir komuta borulayarak kapı kurmayın: `./scripts/check > check.log 2>&1 && git commit …` kalıbını kullanın.
- Yalnızca adlandırılmış yolları commit'leyin: `git commit -- <paths>`; asla `git add -A`, `git add .` veya `commit -a` kullanmayın.

## Spec and ADR numbers
- Yeni spec veya ADR numarası `./scripts/number spec|adr` komutundan alınır; paylaşılan uzak depoda `spec/NNNN` veya `adr/NNNN` etiketiyle rezerve edilir.
- Rezervasyon etiketleri asla silinmez, taşınmaz ve `--tags` ile toplu gönderilmez. CI (`.github/workflows/check.yml`) `spec/**` ve `adr/**` etiketlerini yok sayar.
- Çevrimdışı durumda `--offline` yerel numara üretir; çakışma kontrolünü CI'daki `./scripts/doctor --strict` yakalar.

## Forbidden
- `main` dalına doğrudan commit.
- Paylaşılan dallarda `force push` veya geçmiş yeniden yazma. Geri alma = `git revert` (R-11).

## Trivial changes
- Policy: **(1) PR + one reviewer, no spec** — yalnızca `workflows/change-request.md` sınıflandırmasında TRIVIAL olan (etiket, yazım hatası; kabul kriteri veya ortak kod değişmeyen) işler için geçerlidir.
- Her zaman tek dar commit ve `./scripts/check` yeşil olmalıdır. İkinci bir dosya veya yeni test gerekiyorsa yeniden triyaj yapılır.

## Pull requests
- PR şablonu kontrol listesi tamamlanır; CI'da `./scripts/check` (full) yeşil olur; **Squash and merge** ile birleştirilir.
