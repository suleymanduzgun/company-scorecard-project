import { useState, type FormEvent } from 'react';
import { authClient, type AuthenticatedUser } from '../../shared/api/authClient';

interface RegisterPageProps {
  onSuccess: (user: AuthenticatedUser) => void;
  onSwitchToLogin: () => void;
}

export function RegisterPage({ onSuccess, onSwitchToLogin }: RegisterPageProps) {
  const [organizationName, setOrganizationName] = useState('');
  const [currency, setCurrency] = useState('TRY');
  const [fiscalYearStartMonth, setFiscalYearStartMonth] = useState(1);
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);
    setSubmitting(true);
    try {
      const user = await authClient.register({
        organizationName,
        currency,
        fiscalYearStartMonth,
        fullName,
        email,
        password,
      });
      onSuccess(user);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Kayıt tamamlanamadı.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-slate-50 px-4 py-8">
      <div className="w-full max-w-md rounded-2xl border border-slate-200 bg-white shadow-sm overflow-hidden">
        <div className="px-6 py-5 bg-[#0F1E36] text-white">
          <h1 className="text-base font-bold tracking-wider">ŞİRKET KARNESİ</h1>
          <p className="text-xs text-slate-300 mt-1">Yeni kurum oluştur — Şirket Sahibi hesabı</p>
        </div>

        <div className="p-6 space-y-4">
          {error && (
            <div
              role="alert"
              className="rounded-lg border border-red-200 bg-red-50 px-3.5 py-2.5 text-xs text-red-800"
            >
              {error}
            </div>
          )}

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
            <a
              href="/api/v1/auth/oauth/google/start"
              className="flex items-center justify-center gap-2 px-3 py-2 rounded-lg border border-slate-300 bg-white text-xs font-medium text-slate-700 hover:bg-slate-50"
            >
              <span className="font-bold text-blue-600">G</span>
              <span>Google ile kayıt</span>
            </a>
            <a
              href="/api/v1/auth/oauth/microsoft/start"
              className="flex items-center justify-center gap-2 px-3 py-2 rounded-lg border border-slate-300 bg-white text-xs font-medium text-slate-700 hover:bg-slate-50"
            >
              <span className="font-bold text-sky-600">⊞</span>
              <span>Microsoft ile kayıt</span>
            </a>
          </div>

          <form onSubmit={(e) => void handleSubmit(e)} className="space-y-3">
            <div>
              <label htmlFor="reg-org" className="block text-xs font-medium text-slate-700 mb-1">
                Kurum adı
              </label>
              <input
                id="reg-org"
                type="text"
                required
                value={organizationName}
                onChange={(e) => setOrganizationName(e.target.value)}
                className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
              />
            </div>

            <div className="grid grid-cols-2 gap-2.5">
              <div>
                <label
                  htmlFor="reg-currency"
                  className="block text-xs font-medium text-slate-700 mb-1"
                >
                  Para birimi
                </label>
                <select
                  id="reg-currency"
                  value={currency}
                  onChange={(e) => setCurrency(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white"
                >
                  <option value="TRY">TRY (₺)</option>
                  <option value="USD">USD ($)</option>
                  <option value="EUR">EUR (€)</option>
                </select>
              </div>
              <div>
                <label
                  htmlFor="reg-fiscal"
                  className="block text-xs font-medium text-slate-700 mb-1"
                >
                  Mali yıl başlangıcı
                </label>
                <select
                  id="reg-fiscal"
                  value={fiscalYearStartMonth}
                  onChange={(e) => setFiscalYearStartMonth(Number(e.target.value))}
                  className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white"
                >
                  <option value={1}>Ocak (1)</option>
                  <option value={4}>Nisan (4)</option>
                  <option value={7}>Temmuz (7)</option>
                  <option value={10}>Ekim (10)</option>
                </select>
              </div>
            </div>

            <div>
              <label htmlFor="reg-name" className="block text-xs font-medium text-slate-700 mb-1">
                Ad Soyad
              </label>
              <input
                id="reg-name"
                type="text"
                required
                value={fullName}
                onChange={(e) => setFullName(e.target.value)}
                className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
              />
            </div>

            <div>
              <label htmlFor="reg-email" className="block text-xs font-medium text-slate-700 mb-1">
                E-posta
              </label>
              <input
                id="reg-email"
                type="email"
                required
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
              />
            </div>

            <div>
              <label
                htmlFor="reg-password"
                className="block text-xs font-medium text-slate-700 mb-1"
              >
                Parola (en az 8 karakter, harf + rakam)
              </label>
              <input
                id="reg-password"
                type="password"
                required
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
              />
            </div>

            <button
              type="submit"
              disabled={submitting}
              className="w-full py-2.5 rounded-lg text-sm font-semibold text-white bg-[#1D64D8] disabled:opacity-60 cursor-pointer"
            >
              {submitting ? 'Kurum oluşturuluyor...' : 'Kurumu oluştur ve başla'}
            </button>
          </form>

          <div className="text-center text-xs text-slate-500">
            Zaten hesabınız var mı?{' '}
            <button
              type="button"
              onClick={onSwitchToLogin}
              className="font-semibold underline text-[#1D64D8] cursor-pointer"
            >
              Giriş yap
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
