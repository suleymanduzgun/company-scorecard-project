# Spec 0002 — Çok Kiracılı Kurum, Kimlik Doğrulama ve RBAC

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0002-plan.md`
- Self-critique: done

## Intent
Bir KOBİ'nin yöneticisi (Şirket Sahibi / GM), Şirket Karnesi'nde kendi izole kurumunu oluşturabilmeli, ekibindeki kişileri doğru rollerle (`sahip`, `satış`, `finans`, `görüntüleyici`) sisteme ekleyebilmeli ve hem e-posta/parola hem de Google veya Microsoft hesaplarıyla güvenli biçimde giriş yapılabilmesini sağlamalıdır. Sistem, her kullanıcının yalnızca kendi kurumunun verilerine eriştiğini ve yalnızca rolünün izin verdiği işlemleri yapabildiğini garanti etmelidir — özellikle `görüntüleyici` hiçbir veriyi değiştirememelidir. Başarı, iki farklı kurum arasında sıfır veri sızıntısı ve tüm rol sınırlarının otomatik testlerle kanıtlanmasıdır. Kurumsal SSO (SAML/OIDC), çoklu kurum üyeliği, e-posta ile şifre sıfırlama ve iş modülleri (Teklif/İş/Gelir/Gider/Hedef) bu spec'in kapsamı dışındadır.

## Requirements
- Yeni bir kullanıcı kurum adı, kendi adı, e-posta ve parolasıyla (veya Google/Microsoft hesabıyla) kayıt olarak yeni bir kurum açabilmeli; varsayılan para birimi `TRY` ve mali yıl başlangıcı `Ocak` ile oluşan kurumda otomatik `sahip` rolünü almalıdır.
- Kayıtlı kullanıcılar e-posta + parola veya Google / Microsoft hesaplarıyla giriş yapabilmeli, oturumları güvenli biçimde sürmeli ve istediklerinde çıkış yapabilmelidir.
- Parola en az 8 karakter uzunluğunda olmalı ve en az bir harf ile bir rakam içermelidir; hatalı girişte hangi alanın yanlış olduğu veya e-postanın sistemde kayıtlı olup olmadığı sızdırılmamalı, art arda 5 hatalı denemede hesap 15 dakika kilitlenmelidir.
- Google veya Microsoft ile giriş yapan bir kullanıcı sistemde mevcut e-postasıyla eşleşirse kendi kurumuna ve rolüne bağlanmalı; sistemde kaydı yoksa yeni kurum oluşturma akışına yönlendirilmelidir.
- Kimliği doğrulanmamış istekler (sağlık kontrolü ve giriş/kayıt akışları dışında) varsayılan olarak reddedilmelidir.
- Yalnızca `sahip` rolündeki kullanıcılar kurum bilgilerini görebilir/yönetebilir, kendi kurumlarına yeni ekip üyesi (ad, e-posta, rol, ilk parola) ekleyebilir ve ekip üyelerinin rollerini güncelleyebilir.
- Bir kurumda en az bir `sahip` kalması zorunludur; kurumun son `sahip` kullanıcısının rolü düşürülemez.
- Her kullanıcı yalnızca kendi kurumunun (`org_id`) verilerine erişebilir; başka bir kuruma ait kaynağa erişim veya değiştirme denemesi varlık bilgisi sızdırmadan "bulunamadı" olarak reddedilir.
- `görüntüleyici` rolü sistemde hiçbir yazma işlemi yapamaz; `satış`, `finans` ve `görüntüleyici` rolleri kurum/kullanıcı yönetimi işlemlerinde yetkisiz olarak reddedilir.

## User experience
- **Flow:**
  1. Oturumsuz kullanıcı uygulamayı açar → **Giriş ekranına** yönlenir → e-posta/parola veya **Google / Microsoft ile giriş** yapar → Karne kabuğuna girer; hesabı yoksa **Kurum Kaydı** ekranından yeni kurum açar.
  2. Oturumlu kullanıcı üst çubukta adını, rolünü ve **Çıkış yap** düğmesini görür; sol menüde **Ayarlar** bölümü etkindir.
  3. `sahip` rolü **Ayarlar** ekranında kurum özetini, ekip listesini, rol değiştirme denetimini ve yeni kullanıcı ekleme formunu görür; diğer roller (`satış`, `finans`, `görüntüleyici`) Ayarlar yönetim ekranında yetkisiz uyarısı görür.
- **States:**
  - *Loading:* Giriş/oturum kontrolü veya ekip listesi yüklenirken yükleniyor göstergesi görünür.
  - *Success:* Giriş sonrası Karne kabuğu + üst çubukta kullanıcı profili/rolü; Ayarlar'da kurum bilgisi ve kullanıcı listesi.
  - *Error:* Hatalı girişte "E-posta veya parola hatalı" uyarısı, kilitli hesapta bekleme uyarısı, geçersiz parola veya tekrar eden e-postada anlaşılır Türkçe doğrulama mesajı.
  - *No permission:* `sahip` dışındaki roller Ayarlar yönetim bölümünde açık Türkçe yetkisiz uyarısı görür, ekleme/düzenleme denetimleri sunulmaz.
  - *Empty:* Yeni kurulan kurumda ekip listesi yalnız kurucu `sahip` kullanıcısını gösterir.
- **Design reference:** Etkileşimli mockup artifact'i: `spec-0002-auth-tenancy-mockup.html` (v1, 2026-12-12) — `sirket-karnesi-domain-brief.pdf` (v1.0) görsel dili ve bilgi mimarisi referans alınarak üretilmiştir.
- **Accessibility:** Tüm form alanları `<label>` ile bağlıdır, hata ve yetkisiz mesajları `role="alert"` taşır, tüm düğmeler ve seçiciler klavyeyle erişilebilirdir.

## Constraints & out of scope
- **Sensitive area:** `Tenant isolation (org_id)`, `Auth & RBAC` *(her iki hassas alana dokunur: tüm kapılar — spec, plan, triyaj, ship — insanda kalır; her düzeltme turu yeniden incelenir; tek-geçişli inceleme uygulanmaz)*.
- **Kapsam dışı:** Kurumsal SSO (SAML/OIDC), çoklu kurum üyeliği, e-posta doğrulama/şifre sıfırlama e-postaları, kullanıcı silme/arşivleme, iş modülleri (Müşteri/Teklif/İş/Gelir/Gider/Hedef).
- **Güvenlik sınırları (`docs/security.md`):** Oturum `HttpOnly`, `Secure`, `SameSite=Lax` cookie ile yönetilir (`localStorage` token yasak); yazma uçlarında CSRF koruması bulunur; `org_id` asla istemci isteğinden okunmaz; parolalar güçlü özet (hash) ile saklanır.

## Acceptance criteria
- [x] AC-1 — Geçerli kurum adı, ad soyad, büyük/küçük harf duyarsız benzersiz e-posta ve kurallara uygun parola ile kayıt yapıldığında yeni izole kurum (`TRY`, `Ocak` varsayılanlarıyla) ve `sahip` rolünde kullanıcı oluşur, oturum güvenli `HttpOnly` cookie ile açılır.
- [x] AC-2 — Kayıtlı kullanıcı doğru e-posta ve parolayla giriş yapabilir ve çıkış yaptığında oturum geçersiz kılınır; oturumsuz istekler korumalı kaynaklarda reddedilir (`401`).
- [x] AC-3 — Geçersiz parola (8 karakterden kısa veya harf/rakam eksik) kayıt/ekleme sırasında reddedilir; hatalı girişte genel Türkçe hata döner (kayıtlı e-posta sızmaz) ve art arda 5 başarısız denemede hesap 15 dakika kilitlenir.
- [x] AC-4 — Google veya Microsoft OAuth/OIDC akışı tamamlandığında: mevcut kullanıcı kendi kurum ve rolüyle oturum açar; sistemde kaydı olmayan yeni kullanıcı "Kurum bilgilerini tamamla" adımıyla yeni kurum + `sahip` hesabı oluşturup oturum açar; sağlayıcı yapılandırılmamışsa veya giriş iptal/başarısız olursa kullanıcı anlaşılır Türkçe hata ile Giriş ekranına döner (otomatik testlerde test stub'ı ile deterministik kanıtlanır).
- [x] AC-5 — Yalnızca `sahip` rolü kendi kurumuna yeni kullanıcı (ad, büyük/küçük harf duyarsız benzersiz e-posta, rol, ilk parola) ekleyebilir ve kurum içi kullanıcıların rollerini güncelleyebilir; aynı e-posta ile (büyük/küçük harf farkı dahil) tekrar kayıt reddedilir.
- [x] AC-6 — Kurumun son `sahip` kullanıcısının rolünü düşürme girişimi iş kuralıyla reddedilir (kurum sahipsiz bırakılamaz).
- [x] AC-7 — `görüntüleyici` rolü hiçbir yazma işleminde başarılı olamaz (`403`); `satış`, `finans` ve `görüntüleyici` rolleri kullanıcı/kurum yönetimi işlemlerinde reddedilir (`403`).
- [x] AC-8 — Kiracı izolasyonu: Kurum A'daki bir `sahip`, Kurum B'ye ait kullanıcı veya kurum kayıtlarını listeleyemez, okuyamaz veya rolünü değiştiremez; çapraz kiracı erişim denemesi varlık sızdırmadan `404` döner (gerçek PostgreSQL entegrasyon testiyle kanıtlanır).
- [x] AC-9 — Arayüzde oturumsuz kullanıcı Giriş (e-posta + Google/Microsoft) ve Kurum Kaydı ekranlarını, hatalı giriş uyarısını ve yükleniyor durumunu görür; oturumlu kullanıcı üst çubukta adını/rolünü ve Çıkış yap düğmesini görür.
- [x] AC-10 — Arayüzde Ayarlar ekranı `sahip` için kurum bilgisi + ekip listesi + kullanıcı ekleme/rol güncelleme sunar; `sahip` dışındaki rollerde yetkisiz uyarısı (`role="alert"`) gösterir ve yönetim formlarını gizler.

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
| Review findings: real / noise / deferred | 6 / 0 / 2 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |
