import type { ReactNode } from 'react';
import type { AuthenticatedUser } from '../api/authClient';

export type ActivePage = 'scorecard' | 'quotes' | 'settings';

export interface NavItem {
  id: string;
  label: string;
  page?: ActivePage;
  disabled?: boolean;
}

const NAV_ITEMS: readonly NavItem[] = [
  { id: 'scorecard', label: 'Karne', page: 'scorecard' },
  { id: 'quotes', label: 'Teklif Hattı', page: 'quotes' },
  { id: 'jobs', label: 'İşler ve Gelir', disabled: true },
  { id: 'expenses', label: 'Giderler', disabled: true },
  { id: 'targets', label: 'Hedefler', disabled: true },
  { id: 'settings', label: 'Ayarlar', page: 'settings' },
];

interface AppShellProps {
  statusBadge?: ReactNode;
  activePage?: ActivePage;
  onNavigate?: (page: ActivePage) => void;
  user?: AuthenticatedUser | null;
  onLogout?: () => void;
  children: ReactNode;
}

export function AppShell({
  statusBadge,
  activePage = 'scorecard',
  onNavigate,
  user,
  onLogout,
  children,
}: AppShellProps) {
  const navigationEnabled = Boolean(onNavigate);

  return (
    <div className="min-h-screen flex flex-col md:flex-row bg-slate-50 text-slate-900">
      <aside className="w-full md:w-60 shrink-0 bg-[#0F1E36] text-slate-200 flex flex-col justify-between">
        <div>
          <div className="px-5 py-4 border-b border-white/10">
            <div className="text-sm font-bold tracking-wider text-white">ŞİRKET KARNESİ</div>
            <div className="text-xs text-slate-400 mt-0.5">
              {user ? user.organizationName : 'Yönetim Karnesi'}
            </div>
          </div>

          <nav className="p-3 space-y-1" aria-label="Ana gezinme">
            {NAV_ITEMS.map((item) => {
              const isEnabled =
                item.page === 'scorecard' || (Boolean(item.page) && navigationEnabled);
              const isActive = item.page === activePage && isEnabled;

              if (isEnabled && item.page) {
                return (
                  <a
                    key={item.id}
                    href={`#${item.id}`}
                    aria-current={isActive ? 'page' : undefined}
                    onClick={(event) => {
                      if (onNavigate && item.page) {
                        event.preventDefault();
                        onNavigate(item.page);
                      }
                    }}
                    className={
                      isActive
                        ? 'flex items-center justify-between px-3 py-2 rounded-lg text-sm font-semibold text-white bg-[#1D64D8]'
                        : 'flex items-center justify-between px-3 py-2 rounded-lg text-sm text-slate-200 hover:bg-white/10'
                    }
                  >
                    <span>{item.label}</span>
                  </a>
                );
              }

              return (
                <span
                  key={item.id}
                  role="link"
                  aria-disabled="true"
                  tabIndex={0}
                  title="Sonraki özelliklerde eklenecek"
                  className="flex items-center justify-between px-3 py-2 rounded-lg text-sm text-slate-400 cursor-not-allowed select-none"
                >
                  <span>{item.label}</span>
                  <span className="text-[11px] px-1.5 py-0.5 rounded bg-white/10 text-slate-300">
                    Yakında
                  </span>
                </span>
              );
            })}
          </nav>
        </div>

        <div className="px-5 py-3 border-t border-white/10 text-xs text-slate-400 hidden md:block">
          <div>Şirket Karnesi v1.0</div>
        </div>
      </aside>

      <div className="flex-1 flex flex-col min-w-0">
        <header className="px-6 py-3.5 bg-white border-b border-slate-200 flex flex-wrap items-center justify-between gap-3">
          <div className="text-sm font-medium text-slate-600">
            {activePage === 'settings' ? (
              <span className="text-slate-900 font-semibold">Ayarlar — Kurum ve Ekip</span>
            ) : activePage === 'quotes' ? (
              <span className="text-slate-900 font-semibold">Teklif Hattı</span>
            ) : (
              <>
                Karne — <span className="text-slate-900 font-semibold">Özet</span>
              </>
            )}
          </div>
          <div className="flex items-center gap-3">
            {statusBadge && <div aria-live="polite">{statusBadge}</div>}
            {user && (
              <div className="flex items-center gap-3 pl-2 border-l border-slate-200">
                <div className="text-right">
                  <div className="text-xs font-semibold text-slate-900">{user.fullName}</div>
                  <div className="text-[11px] text-slate-500">{user.roleDisplayName}</div>
                </div>
                {onLogout && (
                  <button
                    type="button"
                    onClick={onLogout}
                    className="px-2.5 py-1.5 rounded-md border border-slate-300 text-xs font-medium text-slate-700 hover:bg-slate-50 cursor-pointer"
                  >
                    Çıkış yap
                  </button>
                )}
              </div>
            )}
          </div>
        </header>

        <main className="p-6 flex-1">{children}</main>
      </div>
    </div>
  );
}
