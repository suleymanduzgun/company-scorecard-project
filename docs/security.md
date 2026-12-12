# Security

## Secrets
- Sırlar (parola, OAuth client secret, SMTP anahtarı, bağlantı dizeleri) asla repoya, spec'lere, prompt'lara veya sohbete girmez.
- Yerel geliştirmede backend için `dotnet user-secrets`, frontend için gitignored `.env.local` kullanılır; repoda yalnızca sahte yer tutucularla `.env.example` bulunur.
- Ajanlar hata ayıklarken bile sır değerlerini asla yazdırmaz.

## Input & output
- Tüm dış girdiler API sınırında şema ve alan kurallarına göre doğrulanır; SQL sorguları yalnızca EF Core parametreli sorgularıyla çalışır (ham string birleştirme yasak).
- **Excel içe aktarım (`.xlsx`):** Yalnızca `.xlsx` içerik tipi kabul edilir, dosya boyutu (5 MB) ve satır sayısı üst sınırla kısıtlanır; formül enjeksiyonuna (`=`, `+`, `-`, `@` ile başlayan hücreler) karşı temizleme/kaçış uygulanır.
- Hata yanıtları RFC 9457 `ProblemDetails` biçimindedir; stack trace, SQL detayı veya başka kiracıya ait kayıt varlığı (`404` dönülür, `403` değil) sızdırılmaz.

## AuthN / AuthZ
- **Kimlik doğrulama:** E-posta + parola (ASP.NET Core Identity ile güçlü parola özeti: Argon2id veya PBKDF2-SHA256) ve Google / Microsoft OAuth 2.0 / OIDC girişi.
- **Oturum:** `HttpOnly`, `Secure`, `SameSite=Lax` cookie tabanlı oturum; `localStorage`/`sessionStorage`'da token saklanmaz. Tüm yazma uçlarında CSRF koruması uygulanır.
- **Varsayılan red (Default-deny):** Tüm API uçları varsayılan olarak kimlik doğrulama gerektirir (`FallbackPolicy`); yalnızca giriş/kayıt/sağlık uçları açıkça anonim işaretlenir.
- **RBAC:** Her uç açık rol politikası taşır (`sahip`, `satış`, `finans`, `görüntüleyici`). `görüntüleyici` rolü hiçbir yazma (`POST`, `PUT`, `PATCH`, `DELETE`) ucunu çağıramaz.
- **Çok kiracılılık izolasyonu:** `org_id` asla istemci isteğinden okunmaz; yalnızca doğrulanmış oturumdan (`ITenantContext`) gelir ve EF Core global query filter ile her sorguda zorunlu kılınır.

## Dependencies
- Yalnızca aktif bakımlı ve izin verici lisanslı (**MIT**, **Apache-2.0**, **BSD**) üçüncü parti paketler eklenebilir; **GPL / AGPL** lisanslı paketler yasaktır.
- Yeni bir NuGet veya npm paketi eklenmeden önce planda kısa gerekçesi yazılır.
- Bilinen güvenlik açıkları `dotnet list package --vulnerable` ve `pnpm audit` ile takip edilir; kritik/yüksek CVE içeren paketlerle yayın yapılmaz.

## Review lens
Security is a mandatory dimension of every independent review (see `prompts/review.md`), not a
separate afterthought phase.
