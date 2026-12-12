import { useCallback, useEffect, useState, type FormEvent } from 'react';
import type { AuthenticatedUser } from '../../shared/api/authClient';
import {
  quotesClient,
  type CustomerDto,
  type LossReason,
  type QuoteDto,
  type QuotesPipelineDto,
  type QuoteStatus,
} from '../../shared/api/quotesClient';
import { AppShell, type ActivePage } from '../../shared/layout/AppShell';
import { CustomersModal } from './CustomersModal';
import { NewQuoteModal } from './NewQuoteModal';

interface QuotesPipelinePageProps {
  user: AuthenticatedUser;
  onNavigate: (page: ActivePage) => void;
  onLogout: () => void;
  loadPipeline?: (status: string) => Promise<QuotesPipelineDto>;
  loadCustomers?: () => Promise<CustomerDto[]>;
}

const formatMoney = (amount: number, currency: string) =>
  new Intl.NumberFormat('tr-TR', {
    style: 'currency',
    currency,
    maximumFractionDigits: 0,
  }).format(amount);

const STATUS_BADGE: Record<QuoteStatus, string> = {
  Draft: 'bg-slate-100 text-slate-700',
  Sent: 'bg-blue-100 text-blue-800',
  InRevision: 'bg-amber-100 text-amber-800',
  Won: 'bg-emerald-100 text-emerald-800',
  Lost: 'bg-red-100 text-red-800',
  Abandoned: 'bg-slate-200 text-slate-600',
};

export function QuotesPipelinePage({
  user,
  onNavigate,
  onLogout,
  loadPipeline = quotesClient.getPipeline,
  loadCustomers = quotesClient.listCustomers,
}: QuotesPipelinePageProps) {
  const canManageSales = user.role === 'Owner' || user.role === 'Sales';
  const [statusFilter, setStatusFilter] = useState('all');
  const [pipeline, setPipeline] = useState<QuotesPipelineDto | null>(null);
  const [customers, setCustomers] = useState<CustomerDto[]>([]);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [showCustomers, setShowCustomers] = useState(false);
  const [showNewQuote, setShowNewQuote] = useState(false);
  const [revAmount, setRevAmount] = useState('');
  const [revNote, setRevNote] = useState('');
  const [lossReason, setLossReason] = useState<LossReason>('Price');

  const refresh = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [pipe, custs] = await Promise.all([loadPipeline(statusFilter), loadCustomers()]);
      setPipeline(pipe);
      setCustomers(custs);
      setSelectedId((prev) =>
        prev && pipe.quotes.some((q) => q.id === prev) ? prev : (pipe.quotes[0]?.id ?? null),
      );
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Teklif hattı yüklenemedi.');
    } finally {
      setLoading(false);
    }
  }, [loadPipeline, loadCustomers, statusFilter]);

  useEffect(() => {
    void refresh();
  }, [refresh]);

  const selectedQuote: QuoteDto | null =
    pipeline?.quotes.find((q) => q.id === selectedId) ?? pipeline?.quotes[0] ?? null;

  const isSelectedOpen =
    selectedQuote !== null &&
    (selectedQuote.status === 'Draft' ||
      selectedQuote.status === 'Sent' ||
      selectedQuote.status === 'InRevision');

  const handleAddRevision = async (event: FormEvent) => {
    event.preventDefault();
    if (!selectedQuote) return;
    setActionError(null);
    const parsed = Number(revAmount.replace(/\./g, '').replace(',', '.'));
    if (!Number.isFinite(parsed) || parsed <= 0) {
      setActionError('Geçerli bir pozitif tutar giriniz.');
      return;
    }
    try {
      await quotesClient.addRevision(selectedQuote.id, {
        amount: parsed,
        scopeNote: revNote || undefined,
      });
      setRevAmount('');
      setRevNote('');
      await refresh();
    } catch (err) {
      setActionError(err instanceof Error ? err.message : 'Revizyon eklenemedi.');
    }
  };

  const handleTransition = async (targetStatus: QuoteStatus, reason?: LossReason) => {
    if (!selectedQuote) return;
    setActionError(null);
    try {
      await quotesClient.transitionStatus(selectedQuote.id, {
        targetStatus,
        lossReason: reason,
      });
      await refresh();
    } catch (err) {
      setActionError(err instanceof Error ? err.message : 'Durum güncellenemedi.');
    }
  };

  return (
    <AppShell activePage="quotes" onNavigate={onNavigate} user={user} onLogout={onLogout}>
      <div className="space-y-5 max-w-6xl">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-xl font-bold text-slate-900">
              Açık teklifler —{' '}
              {pipeline ? formatMoney(pipeline.summary.openTotalAmount, user.currency) : '—'}
            </h1>
            {pipeline && (
              <p className="text-xs text-slate-500 mt-0.5">
                {pipeline.summary.openCount} açık · kazanılan {pipeline.summary.wonCount} ·
                kaybedilen {pipeline.summary.lostCount} · kazanma oranı{' '}
                {pipeline.summary.winRateByCountPercent !== null
                  ? `%${pipeline.summary.winRateByCountPercent}`
                  : '—'}{' '}
                (tutar bazında{' '}
                {pipeline.summary.winRateByAmountPercent !== null
                  ? `%${pipeline.summary.winRateByAmountPercent}`
                  : '—'}
                ) · KDV hariç
              </p>
            )}
          </div>

          {canManageSales && (
            <div className="flex items-center gap-2 text-xs">
              <button
                type="button"
                onClick={() => setShowCustomers(true)}
                className="px-3 py-2 rounded-lg border border-slate-300 bg-white font-medium text-slate-700 cursor-pointer"
              >
                Müşteriler ({customers.length})
              </button>
              <button
                type="button"
                onClick={() => setShowNewQuote(true)}
                className="px-3.5 py-2 rounded-lg font-semibold text-white bg-[#1D64D8] cursor-pointer"
              >
                + Yeni Teklif
              </button>
            </div>
          )}
        </div>

        {!canManageSales && (
          <div
            role="status"
            className="rounded-lg border border-amber-300 bg-amber-50 px-4 py-2.5 text-xs text-amber-900"
          >
            <strong>Salt okunur görünüm:</strong> Mevcut rolünüz ({user.roleDisplayName}) teklif ve
            müşteri kaydı eklemeye veya değiştirmeye izin vermez.
          </div>
        )}

        {loading && (
          <div
            aria-busy="true"
            className="rounded-lg border border-slate-200 bg-white p-5 text-xs text-slate-600"
          >
            Teklif hattı yükleniyor...
          </div>
        )}

        {!loading && error && (
          <div
            role="alert"
            className="rounded-xl border border-red-200 bg-red-50 p-5 max-w-xl space-y-2 text-xs"
          >
            <h2 className="font-bold text-red-900">Teklif hattı yüklenemedi</h2>
            <p className="text-red-800">{error}</p>
            <button
              type="button"
              onClick={() => void refresh()}
              className="px-3.5 py-1.5 rounded-lg font-semibold text-white bg-[#1D64D8] cursor-pointer"
            >
              Tekrar dene
            </button>
          </div>
        )}

        {!loading && !error && pipeline && (
          <>
            <div className="flex items-center gap-2 text-xs">
              <label htmlFor="status-filter" className="text-slate-600 font-medium">
                Durum:
              </label>
              <select
                id="status-filter"
                value={statusFilter}
                onChange={(e) => setStatusFilter(e.target.value)}
                className="px-2.5 py-1.5 rounded-lg border border-slate-300 bg-white"
              >
                <option value="all">Tümü</option>
                <option value="open">Açık</option>
                <option value="Won">Kazanıldı</option>
                <option value="Lost">Kaybedildi</option>
              </select>
            </div>

            {pipeline.quotes.length === 0 ? (
              <div className="rounded-xl border border-dashed border-slate-300 bg-white p-8 text-center space-y-2.5 text-xs">
                <h2 className="font-bold text-sm text-slate-900">
                  {statusFilter === 'all'
                    ? 'Henüz teklif bulunmuyor'
                    : 'Seçili filtreye uyan teklif yok'}
                </h2>
                <p className="text-slate-500">
                  {statusFilter === 'all'
                    ? 'İlk müşterinizi ekleyip TKF numaralı teklifinizi oluşturabilirsiniz.'
                    : 'Farklı bir durum filtresi seçerek diğer teklifleri görüntüleyebilirsiniz.'}
                </p>
                {canManageSales && statusFilter === 'all' && (
                  <button
                    type="button"
                    onClick={() => setShowNewQuote(true)}
                    className="px-4 py-2 rounded-lg font-semibold text-white bg-[#1D64D8] cursor-pointer"
                  >
                    + İlk Teklifi Oluştur
                  </button>
                )}
              </div>
            ) : (
              <div className="grid grid-cols-1 lg:grid-cols-3 gap-4 items-start">
                <div className="lg:col-span-2 rounded-xl bg-white border border-slate-200 overflow-x-auto">
                  <table className="w-full text-xs text-left border-collapse">
                    <thead>
                      <tr className="border-b border-slate-200 text-slate-500">
                        <th className="py-2.5 px-3">TEKLİF</th>
                        <th className="py-2.5 px-3">MÜŞTERİ</th>
                        <th className="py-2.5 px-3 text-right">TUTAR</th>
                        <th className="py-2.5 px-3">DURUM</th>
                        <th className="py-2.5 px-3 text-right">YAŞ</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {pipeline.quotes.map((q) => (
                        <tr
                          key={q.id}
                          tabIndex={0}
                          aria-selected={selectedQuote?.id === q.id}
                          onClick={() => setSelectedId(q.id)}
                          onKeyDown={(e) => {
                            if (e.key === 'Enter' || e.key === ' ') {
                              e.preventDefault();
                              setSelectedId(q.id);
                            }
                          }}
                          className={`cursor-pointer focus:outline-none focus:ring-2 focus:ring-inset focus:ring-[#1D64D8] ${selectedQuote?.id === q.id ? 'bg-blue-50' : 'hover:bg-slate-50'}`}
                        >
                          <td className="py-2.5 px-3">
                            <div className="font-semibold text-slate-900">{q.title}</div>
                            <div className="text-[11px] text-slate-500">
                              {q.quoteNumber} · {q.currentRevisionLabel}
                            </div>
                          </td>
                          <td className="py-2.5 px-3 text-slate-600">{q.customerName}</td>
                          <td className="py-2.5 px-3 text-right font-semibold tabular-nums">
                            {formatMoney(q.currentAmount, user.currency)}
                          </td>
                          <td className="py-2.5 px-3">
                            <span
                              className={`px-2 py-0.5 rounded font-semibold text-[10px] ${STATUS_BADGE[q.status]}`}
                            >
                              {q.statusDisplayName}
                            </span>
                          </td>
                          <td className="py-2.5 px-3 text-right text-slate-500">
                            {q.ageDays !== null ? `${q.ageDays} g` : '—'}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>

                {selectedQuote && (
                  <aside className="rounded-xl bg-white border border-slate-200 p-4 space-y-3.5 text-xs">
                    <div>
                      <h2 className="font-bold text-slate-900">
                        {selectedQuote.quoteNumber} — REVİZYON GEÇMİŞİ
                      </h2>
                      <div className="text-slate-500 mt-0.5">
                        {selectedQuote.title} · {selectedQuote.customerName}
                      </div>
                    </div>

                    {actionError && (
                      <div
                        role="alert"
                        className="rounded-lg border border-red-200 bg-red-50 p-2 text-red-800"
                      >
                        {actionError}
                      </div>
                    )}

                    <div className="space-y-2.5">
                      {selectedQuote.revisions.map((rev) => (
                        <div key={rev.id} className="border-l-2 border-blue-400 pl-3 py-0.5">
                          <div className="font-bold text-slate-900">
                            {rev.revisionLabel} · {formatMoney(rev.amount, user.currency)}
                          </div>
                          {rev.scopeNote && <div className="text-slate-500">{rev.scopeNote}</div>}
                        </div>
                      ))}
                    </div>

                    <div className="rounded-lg bg-slate-50 border border-slate-200 p-2.5 text-[11px] text-slate-600">
                      <strong>Revizyon kuralı:</strong> Eski sürümler silinmez; teklif tek kayıt,
                      sürümler salt-ekleme zinciridir.
                    </div>

                    {canManageSales && isSelectedOpen && (
                      <div className="space-y-3 pt-2 border-t border-slate-200">
                        <form onSubmit={(e) => void handleAddRevision(e)} className="space-y-2">
                          <div className="font-semibold text-slate-800">Yeni Revizyon Ekle</div>
                          <input
                            aria-label="Revizyon tutarı"
                            type="text"
                            required
                            placeholder="Yeni tutar (KDV hariç)"
                            value={revAmount}
                            onChange={(e) => setRevAmount(e.target.value)}
                            className="w-full px-2.5 py-1.5 rounded-lg border border-slate-300"
                          />
                          <input
                            aria-label="Revizyon kapsam notu"
                            type="text"
                            placeholder="Kapsam / fark notu"
                            value={revNote}
                            onChange={(e) => setRevNote(e.target.value)}
                            className="w-full px-2.5 py-1.5 rounded-lg border border-slate-300"
                          />
                          <button
                            type="submit"
                            className="w-full py-1.5 rounded-lg font-semibold text-white bg-[#1D64D8] cursor-pointer"
                          >
                            + Revizyon Ekle
                          </button>
                        </form>

                        <div className="space-y-2 pt-2 border-t border-slate-200">
                          {selectedQuote.status === 'Draft' ? (
                            <button
                              type="button"
                              onClick={() => void handleTransition('Sent')}
                              className="w-full py-1.5 rounded-lg border border-blue-300 text-blue-800 font-medium cursor-pointer"
                            >
                              Gönderildi İşaretle
                            </button>
                          ) : (
                            <>
                              <div className="grid grid-cols-2 gap-1.5">
                                <button
                                  type="button"
                                  onClick={() => void handleTransition('Won')}
                                  className="py-1.5 rounded-lg border border-emerald-400 text-emerald-800 font-medium cursor-pointer"
                                >
                                  Kazanıldı
                                </button>
                                <button
                                  type="button"
                                  onClick={() => void handleTransition('Abandoned')}
                                  className="py-1.5 rounded-lg border border-slate-300 text-slate-700 font-medium cursor-pointer"
                                >
                                  Vazgeçildi
                                </button>
                              </div>
                              <div className="flex gap-1.5">
                                <select
                                  aria-label="Kayıp nedeni"
                                  value={lossReason}
                                  onChange={(e) => setLossReason(e.target.value as LossReason)}
                                  className="flex-1 px-2 py-1.5 rounded-lg border border-slate-300 bg-white"
                                >
                                  <option value="Price">Fiyat</option>
                                  <option value="Competitor">Rakip</option>
                                  <option value="Timing">Zamanlama</option>
                                  <option value="Other">Diğer</option>
                                </select>
                                <button
                                  type="button"
                                  onClick={() => void handleTransition('Lost', lossReason)}
                                  className="px-3 py-1.5 rounded-lg border border-red-300 text-red-800 font-medium cursor-pointer"
                                >
                                  Kaybedildi
                                </button>
                              </div>
                            </>
                          )}
                        </div>
                      </div>
                    )}
                  </aside>
                )}
              </div>
            )}
          </>
        )}
      </div>

      {showCustomers && (
        <CustomersModal
          customers={customers}
          onCreate={async (payload) => {
            await quotesClient.createCustomer(payload);
            await refresh();
          }}
          onClose={() => setShowCustomers(false)}
        />
      )}

      {showNewQuote && (
        <NewQuoteModal
          customers={customers}
          onCreate={async (payload) => {
            await quotesClient.createQuote(payload);
            await refresh();
          }}
          onClose={() => setShowNewQuote(false)}
        />
      )}
    </AppShell>
  );
}
