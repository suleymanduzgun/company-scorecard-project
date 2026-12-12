# Domain

Kaynak: [sirket-karnesi-domain-brief.pdf](../sirket-karnesi-domain-brief.pdf) (v1.0) ve bootstrap görüşme kararları.

## Ubiquitous language

| Term | Meaning | Notes / not to be confused with |
|---|---|---|
| Şirket Karnesi (`Scorecard`) | Hedef vs gerçekleşme, açık teklif hattı, gelir−gider, geciken tahsilat ve ileri 3 ay projeksiyonunu gösteren hesaplanan yönetim görünümü | Ayrı bir veritabanı tablosu/varlığı değildir; her zaman sorguyla hesaplanır |
| Kurum (`Organization`) | Çok kiracılı sistemdeki izole müşteri şirketi; tek para birimi (v1), mali yıl başlangıcı ve kurum tanımlı gider kategorilerine sahiptir | Kullanıcı (`User`) veya Müşteri (`Customer`) ile karıştırılmamalı |
| Müşteri (`Customer`) | Kurumun teklif verdiği ve iş yaptığı karşı tarafın hafif kartı (unvan, iletişim, etiketler) | Tam CRM kaydı değildir; aktivite/iletişim geçmişi tutmaz |
| Teklif (`Quote`) | `TKF-YYYY-NNN` kimlikli satış teklifi. Durumlar: `TASLAK → GÖNDERİLDİ → (REVİZYONDA ↔ GÖNDERİLDİ) → KAZANILDI \| KAYBEDİLDİ \| VAZGEÇİLDİ` | Her revizyon yeni bir teklif değildir; aynı teklifin sürüm zinciridir |
| Revizyon (`QuoteRevision`) | Bir teklifin `R0, R1, ...` sürümlerinden her biri (tutar, kapsam notu, tarih) | Salt ekleme (append-only); eski sürüm silinmez veya değiştirilmez; son sürüm geçerlidir |
| İş (`Job`) | `İŞ-NNN` kimlikli sözleşme/proje. Kazanılan teklifin dönüşümü veya teklifsiz doğrudan sözleşme. Durumlar: `AKTİF → TAMAMLANDI \| İPTAL` | Sözleşme tutarı kaynak teklifin son revizyon tutarıdır |
| Gelir Planı Satırı (`RevenueLine`) | İşin aylara (`YYYY-MM`) dağılımı. Durumlar: `BEKLIYOR → TAHSIL_EDILDI` | `GECİKTİ` ayrı bir kalıcı durum değildir; `BEKLIYOR` + dönemi geçmiş = `GECİKTİ` (hesaplanır) |
| Dağıtım Şablonu (`AllocationTemplate`) | İş tutarının aylara bölünme kuralı: tek seferlik / N eşit taksit / aylık tekrarlı (bitişli veya süresiz) / elle düzenleme | Toplam her zaman sözleşme tutarıyla tutarlı olmalıdır |
| Tahsilat (`Collection`) | Bir `RevenueLine` satırının `TAHSIL_EDILDI` olarak işaretlenmesi (tarih + isteğe bağlı not) | v1 nakit esasıdır: hedef gerçekleşmesi yalnız tahsilattan akar |
| Gider (`Expense`) | Tarih, kurum tanımlı kategori, tutar ve isteğe bağlı aylık tekrar kuralı (bitişli/süresiz) olan harcama kaydı | Tekrarlı giderler gelecek aylara projeksiyon üretir |
| Hedef (`Target`) | Dönem (`YYYY-MM`) × metrik (v1: tahsil edilen gelir) hedef tutarı; değişiklik tarihçeli | Çeyrek ve yıl hedefleri ay hedeflerinin toplamıdır (roll-up); elle çeyrek hedefi girilirse fark uyarıyla gösterilir |
| Olay Günlüğü (`EventLog`) | Durum geçişi, revizyon ve hedef değişikliği olaylarını aktör ve zamanla saklayan denetim kaydı | Salt ekleme (append-only); silinmez veya düzenlenmez |

## Business rules
- **BR-1 (Çift veri girişi yasağı):** Hedef gerçekleşmesi asla elle girilmez; yalnızca `Teklif → İş → Gelir Planı Satırı → Tahsilat` zincirinden akar.
- **BR-2 (Nakit esası — v1):** Gerçekleşme = `TAHSIL_EDILDI` durumundaki `RevenueLine` toplamıdır; tahakkuk (hak ediş) esası v1'de yoktur.
- **BR-3 (Teklif sürüm zinciri):** Bir teklife revizyon eklendiğinde yeni `QuoteRevision` (`R0`, `R1`, ...) eklenir; önceki sürümler değiştirilemez ve silinemez. Teklif `KAZANILDI` olduğunda sözleşme tutarı son sürümün tutarıdır.
- **BR-4 (Kayıp nedeni):** `KAYBEDİLDİ` durumuna geçen her teklif için bir kayıp nedeni (`fiyat` / `rakip` / `zamanlama` / `diğer`) zorunludur.
- **BR-5 (Teklifsiz iş):** İş kaydı kazanılan bir tekliften dönüşerek açıldığı gibi doğrudan (teklifsiz) de açılabilir.
- **BR-6 (Geciken tahsilat hesaplaması):** `GECİKTİ` veritabanında saklanmaz; `BEKLIYOR` durumunda olup dönemi mevcut aydan önce olan satırlar sorguda `GECİKTİ` olarak hesaplanır.
- **BR-7 (Kısmi tahsilat):** Bir `RevenueLine` satırının kısmi tahsilatında satır ikiye bölünür: tahsil edilen tutar `TAHSIL_EDILDI` olur, kalan tutar aynı iş ve dönem için yeni bir `BEKLIYOR` satırı olarak açılır.
- **BR-8 (Projeksiyon ufku):** Süresiz aylık tekrarlı işler ve giderler için projeksiyon ufku ileri **12 ay** ile sınırlıdır; bitiş tarihi daha erkense bitiş tarihine kadar üretilir.
- **BR-9 (KDV hariç yönetim tutarları):** v1'de tüm tutarlar kurumun tek para biriminde ve **KDV hariç** olarak tutulur ve gösterilir.
- **BR-10 (Ay kapanışı):** v1'de dönem kilitleme yoktur; geçmiş aylar düzeltilebilir ancak tüm değişiklikler `EventLog`'a kaydedilir.
- **BR-11 (Hedef tarihçesi):** Bir ayın hedef tutarı değiştirildiğinde eski değer, yeni değer, aktör ve zaman bilgisi saklanır ("hedefi küçültüp tutturma" görünür kalır).
- **BR-12 (Excel içe aktarım — v1 zorunlu):** Müşteri, açık teklif ve gider verileri `.xlsx` dosyasından doğrulanarak içe aktarılabilir.
- **BR-13 (Roller):** Dört rol vardır: `sahip` (tam yetki + hedefler), `satış` (müşteri + teklif hattı), `finans` (iş/gelir planı, tahsilat, gider), `görüntüleyici` (tüm ekranlarda salt okunur).

## Key domain invariants
- **INV-1 (Kiracı izolasyonu):** Hiçbir sorgu veya komut bir kurumun (`org_id`) verisini başka bir kuruma gösteremez veya değiştiremez.
- **INV-2 (Tek doğru kaynak — Karne):** Karne rakamları daima canlı kaynak satırlardan hesaplanır; ayrı özet tablosu tutulmadığı için tutarsızlık oluşmaz.
- **INV-3 (Salt-ekleme bütünlüğü):** `QuoteRevision`, `Target` sürüm tarihçesi ve `EventLog` kayıtları oluşturulduktan sonra güncellenemez veya silinemez.
- **INV-4 (Dağıtım toplamı):** Tek seferlik ve N eşit taksit şablonlarında oluşturulan `RevenueLine` tutarlarının toplamı her zaman işin sözleşme tutarına tam eşittir (yuvarlama farkı son taksite eklenir).
- **INV-5 (Salt okunur görüntüleyici):** `görüntüleyici` rolündeki bir kullanıcı sistemde hiçbir veri değişikliği yapamaz.

## Sensitive areas
Aşağıdaki 4 alandan herhangi birine dokunan her spec `Constraints` bölümünde `Sensitive area: <alan adı>` bilgisini belirtmek zorundadır (lite modda bile netleştirme sorulur, tüm kapılar insanda kalır, her düzeltme turu yeniden incelenir):

1. **Tenant isolation (`org_id`):** Çok kiracılı veri sınırı, global query filter, `ITenantContext` ve kiracı kapsamlı sorgular.
2. **Auth & RBAC:** E-posta/parola + Google/Microsoft kimlik doğrulama, oturum yönetimi ve 4 rolün (`sahip`, `satış`, `finans`, `görüntüleyici`) yetkilendirme kuralları.
3. **Money, collections & scorecard calculations:** Teklif → İş tutar dönüşümü, gelir planı dağıtımı, kısmi tahsilat bölme, hedef roll-up ve karne toplamları.
4. **Append-only audit & history records:** `QuoteRevision` zinciri, `Target` değişiklik tarihçesi ve `EventLog` değiştirilemezlik kuralları.
