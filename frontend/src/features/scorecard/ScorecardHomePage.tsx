import { useCallback, useEffect, useState } from 'react';
import type { AuthenticatedUser } from '../../shared/api/authClient';
import { fetchHealth, type HealthResponse } from '../../shared/api/healthClient';
import { AppShell, type ActivePage } from '../../shared/layout/AppShell';

type ViewState = { kind: 'loading' } | { kind: 'ready'; data: HealthResponse } | { kind: 'error' };

interface ScorecardHomePageProps {
  loadHealth?: (signal?: AbortSignal) => Promise<HealthResponse>;
  user?: AuthenticatedUser | null;
  onNavigate?: (page: ActivePage) => void;
  onLogout?: () => void;
}

export function ScorecardHomePage({
  loadHealth = fetchHealth,
  user,
  onNavigate,
  onLogout,
}: ScorecardHomePageProps) {
  const [state, setState] = useState<ViewState>({ kind: 'loading' });

  const checkHealth = useCallback(
    async (signal?: AbortSignal) => {
      setState({ kind: 'loading' });
      try {
        const data = await loadHealth(signal);
        if (!signal?.aborted) {
          setState({ kind: 'ready', data });
        }
      } catch {
        if (!signal?.aborted) {
          setState({ kind: 'error' });
        }
      }
    },
    [loadHealth],
  );

  useEffect(() => {
    const controller = new AbortController();
    void checkHealth(controller.signal);
    return () => controller.abort();
  }, [checkHealth]);

  const statusBadge =
    state.kind === 'loading' ? (
      <span className="inline-flex items-center gap-2 px-3 py-1 rounded-full text-xs font-medium border border-amber-300 bg-amber-50 text-amber-800">
        <span className="w-2 h-2 rounded-full bg-amber-500" />
        <span>Kontrol ediliyor...</span>
      </span>
    ) : state.kind === 'ready' ? (
      <span className="inline-flex items-center gap-2 px-3 py-1 rounded-full text-xs font-medium border border-emerald-300 bg-emerald-50 text-emerald-800">
        <span className="w-2 h-2 rounded-full bg-emerald-500" />
        <span>Sistem hazır</span>
      </span>
    ) : (
      <span className="inline-flex items-center gap-2 px-3 py-1 rounded-full text-xs font-medium border border-red-300 bg-red-50 text-red-800">
        <span className="w-2 h-2 rounded-full bg-red-500" />
        <span>Bağlantı hatası</span>
      </span>
    );

  return (
    <AppShell
      statusBadge={statusBadge}
      activePage="scorecard"
      onNavigate={onNavigate}
      user={user}
      onLogout={onLogout}
    >
      <div className="space-y-6 max-w-6xl">
        <div>
          <h1 className="text-xl font-bold text-slate-900">Çeyreğin durumu</h1>
          <p className="text-xs text-slate-500 mt-1">
            Tüm tutarlar KDV hariç · Yürüyen iskelet başlangıç kabuğu
          </p>
        </div>

        {state.kind === 'loading' && (
          <section aria-busy="true" className="space-y-4">
            <div className="rounded-lg border border-slate-200 bg-white px-4 py-3 text-sm text-slate-700">
              Sistem durumu kontrol ediliyor...
            </div>
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
              {Array.from({ length: 4 }).map((_, index) => (
                <div
                  key={index}
                  className="rounded-xl h-28 bg-white border border-slate-200 p-4 space-y-3"
                >
                  <div className="h-3 w-24 rounded bg-slate-200" />
                  <div className="h-6 w-20 rounded bg-slate-200" />
                </div>
              ))}
            </div>
          </section>
        )}

        {state.kind === 'ready' && (
          <section className="space-y-5">
            <div className="rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-3 flex flex-wrap items-center justify-between gap-2 text-xs text-emerald-900">
              <div>
                <span className="font-semibold">Sistem hazır</span> · API: {state.data.status} ·
                PostgreSQL: {state.data.database}
              </div>
              <button
                type="button"
                onClick={() => void checkHealth()}
                className="font-medium underline text-emerald-800 cursor-pointer"
              >
                Durumu yenile
              </button>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
              <div className="rounded-xl p-4 text-white bg-gradient-to-br from-[#0F1E36] to-[#1B365D] min-h-[116px] flex flex-col justify-between">
                <div className="text-xs font-medium text-slate-300">HEDEF → GERÇEKLEŞEN</div>
                <div className="text-xl font-bold">—</div>
              </div>
              <div className="rounded-xl p-4 bg-white border border-slate-200 min-h-[116px] flex flex-col justify-between">
                <div className="text-xs font-medium text-slate-500">AÇIK TEKLİF HATTI</div>
                <div className="text-xl font-bold text-slate-900">—</div>
              </div>
              <div className="rounded-xl p-4 bg-white border border-slate-200 min-h-[116px] flex flex-col justify-between">
                <div className="text-xs font-medium text-slate-500">BU AY GELİR − GİDER</div>
                <div className="text-xl font-bold text-slate-900">—</div>
              </div>
              <div className="rounded-xl p-4 bg-white border border-slate-200 min-h-[116px] flex flex-col justify-between">
                <div className="text-xs font-medium text-slate-500">GECİKEN TAHSİLAT</div>
                <div className="text-xl font-bold text-slate-900">—</div>
              </div>
            </div>
          </section>
        )}

        {state.kind === 'error' && (
          <section role="alert" className="rounded-xl border border-red-200 bg-red-50 p-6 max-w-xl">
            <h2 className="text-sm font-semibold text-red-900">Sistem bağlantısı kurulamadı</h2>
            <p className="text-xs text-red-800 mt-1.5 leading-relaxed">
              Sunucu veya veritabanı şu anda yanıt vermiyor. Lütfen birkaç saniye sonra tekrar
              deneyin.
            </p>
            <button
              type="button"
              onClick={() => void checkHealth()}
              className="mt-4 px-4 py-2 rounded-lg text-xs font-semibold text-white bg-[#1D64D8] cursor-pointer"
            >
              Tekrar dene
            </button>
          </section>
        )}
      </div>
    </AppShell>
  );
}
