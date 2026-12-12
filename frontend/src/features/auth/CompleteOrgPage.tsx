import { useEffect, useState, type FormEvent } from 'react';
import {
  authClient,
  type AuthenticatedUser,
  type PendingOAuthIdentity,
} from '../../shared/api/authClient';

interface CompleteOrgPageProps {
  onSuccess: (user: AuthenticatedUser) => void;
  onCancel: () => void;
}

export function CompleteOrgPage({ onSuccess, onCancel }: CompleteOrgPageProps) {
  const [pending, setPending] = useState<PendingOAuthIdentity | null>(null);
  const [organizationName, setOrganizationName] = useState('');
  const [fullName, setFullName] = useState('');
  const [currency, setCurrency] = useState('TRY');
  const [fiscalYearStartMonth, setFiscalYearStartMonth] = useState(1);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    authClient
      .getPendingOAuth()
      .then((data) => {
        setPending(data);
        setFullName(data.fullName);
      })
      .catch((err) => {
        setError(err instanceof Error ? err.message : 'Bekleyen giriş oturumu bulunamadı.');
      })
      .finally(() => setLoading(false));
  }, []);

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);
    setSubmitting(true);
    try {
      const user = await authClient.completeOAuthRegistration({
        organizationName,
        currency,
        fiscalYearStartMonth,
        fullName,
      });
      onSuccess(user);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Kurum oluşturulamadı.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-slate-50 px-4 py-8">
      <div className="w-full max-w-md rounded-2xl border border-slate-200 bg-white shadow-sm overflow-hidden">
        <div className="px-6 py-5 bg-[#0F1E36] text-white">
          <h1 className="text-base font-bold tracking-wider">ŞİRKET KARNESİ</h1>
          <p className="text-xs text-slate-300 mt-1">Kurum bilgilerinizi tamamlayın</p>
        </div>

        <div className="p-6 space-y-4">
          {loading && <p className="text-xs text-slate-600">Bilgiler yükleniyor...</p>}

          {error && (
            <div
              role="alert"
              className="rounded-lg border border-red-200 bg-red-50 px-3.5 py-2.5 text-xs text-red-800"
            >
              {error}
            </div>
          )}

          {pending && (
            <form onSubmit={(e) => void handleSubmit(e)} className="space-y-3">
              <div className="text-xs text-slate-600 bg-slate-50 border border-slate-200 rounded-lg px-3 py-2">
                <strong>{pending.provider}</strong> hesabı: {pending.email}
              </div>

              <div>
                <label
                  htmlFor="oauth-org"
                  className="block text-xs font-medium text-slate-700 mb-1"
                >
                  Kurum adı
                </label>
                <input
                  id="oauth-org"
                  type="text"
                  required
                  value={organizationName}
                  onChange={(e) => setOrganizationName(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
                />
              </div>

              <div>
                <label
                  htmlFor="oauth-name"
                  className="block text-xs font-medium text-slate-700 mb-1"
                >
                  Ad Soyad
                </label>
                <input
                  id="oauth-name"
                  type="text"
                  required
                  value={fullName}
                  onChange={(e) => setFullName(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
                />
              </div>

              <div className="grid grid-cols-2 gap-2.5">
                <div>
                  <label
                    htmlFor="oauth-currency"
                    className="block text-xs font-medium text-slate-700 mb-1"
                  >
                    Para birimi
                  </label>
                  <select
                    id="oauth-currency"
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
                    htmlFor="oauth-fiscal"
                    className="block text-xs font-medium text-slate-700 mb-1"
                  >
                    Mali yıl başlangıcı
                  </label>
                  <select
                    id="oauth-fiscal"
                    value={fiscalYearStartMonth}
                    onChange={(e) => setFiscalYearStartMonth(Number(e.target.value))}
                    className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white"
                  >
                    <option value={1}>Ocak (1)</option>
                    <option value={4}>Nisan (4)</option>
                  </select>
                </div>
              </div>

              <button
                type="submit"
                disabled={submitting}
                className="w-full py-2.5 rounded-lg text-sm font-semibold text-white bg-[#1D64D8] disabled:opacity-60 cursor-pointer"
              >
                {submitting ? 'Kaydediliyor...' : 'Kurumu oluştur ve başla'}
              </button>
            </form>
          )}

          <button
            type="button"
            onClick={onCancel}
            className="w-full py-2 text-xs text-slate-600 underline cursor-pointer"
          >
            Giriş ekranına dön
          </button>
        </div>
      </div>
    </div>
  );
}
