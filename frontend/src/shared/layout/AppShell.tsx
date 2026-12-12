import type { ReactNode } from 'react';

export interface NavItem {
  id: string;
  label: string;
  active?: boolean;
  disabled?: boolean;
}

const NAV_ITEMS: readonly NavItem[] = [
  { id: 'scorecard', label: 'Karne', active: true },
  { id: 'quotes', label: 'Teklif Hattı', disabled: true },
  { id: 'jobs', label: 'İşler ve Gelir', disabled: true },
  { id: 'expenses', label: 'Giderler', disabled: true },
  { id: 'targets', label: 'Hedefler', disabled: true },
  { id: 'settings', label: 'Ayarlar', disabled: true },
];

interface AppShellProps {
  statusBadge: ReactNode;
  children: ReactNode;
}

export function AppShell({ statusBadge, children }: AppShellProps) {
  return (
    <div className="min-h-screen flex flex-col md:flex-row bg-slate-50 text-slate-900">
      <aside className="w-full md:w-60 shrink-0 bg-[#0F1E36] text-slate-200 flex flex-col justify-between">
        <div>
          <div className="px-5 py-4 border-b border-white/10">
            <div className="text-sm font-bold tracking-wider text-white">ŞİRKET KARNESİ</div>
            <div className="text-xs text-slate-400 mt-0.5">Yönetim Karnesi</div>
          </div>

          <nav className="p-3 space-y-1" aria-label="Ana gezinme">
            {NAV_ITEMS.map((item) =>
              item.active ? (
                <a
                  key={item.id}
                  href="#karne"
                  aria-current="page"
                  className="flex items-center justify-between px-3 py-2 rounded-lg text-sm font-semibold text-white bg-[#1D64D8]"
                >
                  <span>{item.label}</span>
                </a>
              ) : (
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
              ),
            )}
          </nav>
        </div>

        <div className="px-5 py-3 border-t border-white/10 text-xs text-slate-400 hidden md:block">
          <div>Şirket Karnesi v1.0</div>
          <div className="text-slate-500">Yürüyen İskelet</div>
        </div>
      </aside>

      <div className="flex-1 flex flex-col min-w-0">
        <header className="px-6 py-3.5 bg-white border-b border-slate-200 flex flex-wrap items-center justify-between gap-2">
          <div className="text-sm font-medium text-slate-600">
            Karne — <span className="text-slate-900 font-semibold">Yürüyen İskelet</span>
          </div>
          <div aria-live="polite">{statusBadge}</div>
        </header>

        <main className="p-6 flex-1">{children}</main>
      </div>
    </div>
  );
}
