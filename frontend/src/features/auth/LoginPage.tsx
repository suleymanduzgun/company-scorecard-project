import { useState, type FormEvent } from 'react';
import { authClient, type AuthenticatedUser } from '../../shared/api/authClient';

interface LoginPageProps {
  initialError?: string | null;
  onSuccess: (user: AuthenticatedUser) => void;
  onSwitchToRegister: () => void;
  submitLogin?: (email: string, password: string) => Promise<AuthenticatedUser>;
}

export function LoginPage({
  initialError = null,
  onSuccess,
  onSwitchToRegister,
  submitLogin = authClient.login,
}: LoginPageProps) {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(initialError);

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);
    setSubmitting(true);
    try {
      const user = await submitLogin(email, password);
      onSuccess(user);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'E-posta veya parola hatalı.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-slate-50 px-4 py-8">
      <div className="w-full max-w-md rounded-2xl border border-slate-200 bg-white shadow-sm overflow-hidden">
        <div className="px-6 py-5 bg-[#0F1E36] text-white">
          <h1 className="text-base font-bold tracking-wider">ŞİRKET KARNESİ</h1>
          <p className="text-xs text-slate-300 mt-1">Hesabınıza giriş yapın</p>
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
              <span>Google ile giriş</span>
            </a>
            <a
              href="/api/v1/auth/oauth/microsoft/start"
              className="flex items-center justify-center gap-2 px-3 py-2 rounded-lg border border-slate-300 bg-white text-xs font-medium text-slate-700 hover:bg-slate-50"
            >
              <span className="font-bold text-sky-600">⊞</span>
              <span>Microsoft ile giriş</span>
            </a>
          </div>

          <div className="flex items-center gap-2 text-xs text-slate-400">
            <div className="h-px flex-1 bg-slate-200" />
            <span>veya e-posta ile</span>
            <div className="h-px flex-1 bg-slate-200" />
          </div>

          <form onSubmit={(e) => void handleSubmit(e)} className="space-y-3">
            <div>
              <label
                htmlFor="login-email"
                className="block text-xs font-medium text-slate-700 mb-1"
              >
                E-posta
              </label>
              <input
                id="login-email"
                type="email"
                required
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
              />
            </div>

            <div>
              <label
                htmlFor="login-password"
                className="block text-xs font-medium text-slate-700 mb-1"
              >
                Parola
              </label>
              <input
                id="login-password"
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
              {submitting ? 'Giriş yapılıyor...' : 'Giriş yap'}
            </button>
          </form>

          <div className="text-center text-xs text-slate-500 pt-1">
            Henüz kurum hesabınız yok mu?{' '}
            <button
              type="button"
              onClick={onSwitchToRegister}
              className="font-semibold underline text-[#1D64D8] cursor-pointer"
            >
              Yeni kurum aç
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
