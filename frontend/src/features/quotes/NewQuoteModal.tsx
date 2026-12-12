import { useState, type FormEvent } from 'react';
import type { CustomerDto } from '../../shared/api/quotesClient';

interface NewQuoteModalProps {
  customers: CustomerDto[];
  onCreate: (payload: {
    customerId: string;
    title: string;
    amount: number;
    scopeNote?: string;
    validUntil?: string | null;
  }) => Promise<void>;
  onClose: () => void;
}

export function NewQuoteModal({ customers, onCreate, onClose }: NewQuoteModalProps) {
  const [customerId, setCustomerId] = useState(customers[0]?.id ?? '');
  const [title, setTitle] = useState('');
  const [amount, setAmount] = useState('');
  const [scopeNote, setScopeNote] = useState('');
  const [validUntil, setValidUntil] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);
    const parsedAmount = Number(amount.replace(/\./g, '').replace(',', '.'));
    if (!Number.isFinite(parsedAmount) || parsedAmount <= 0) {
      setError('Geçerli bir pozitif tutar giriniz.');
      return;
    }

    setSaving(true);
    try {
      await onCreate({
        customerId,
        title,
        amount: parsedAmount,
        scopeNote: scopeNote || undefined,
        validUntil: validUntil || null,
      });
      onClose();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Teklif oluşturulamadı.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div
      role="dialog"
      aria-modal="true"
      aria-label="Yeni teklif"
      className="fixed inset-0 z-30 bg-slate-900/40 flex items-center justify-center p-4"
    >
      <div className="bg-white rounded-xl border border-slate-200 max-w-md w-full p-5 space-y-4 shadow-lg">
        <div className="flex items-center justify-between">
          <h2 className="text-sm font-bold text-slate-900">Yeni Teklif (R0)</h2>
          <button
            type="button"
            onClick={onClose}
            className="text-xs text-slate-500 hover:text-slate-800 cursor-pointer"
          >
            Kapat
          </button>
        </div>

        {error && (
          <div
            role="alert"
            className="rounded-lg border border-red-200 bg-red-50 p-2.5 text-xs text-red-800"
          >
            {error}
          </div>
        )}

        {customers.length === 0 ? (
          <p className="text-xs text-slate-600">
            Teklif açmadan önce Müşteriler panelinden en az bir müşteri ekleyin.
          </p>
        ) : (
          <form onSubmit={(e) => void handleSubmit(e)} className="space-y-3 text-xs">
            <div>
              <label htmlFor="q-customer" className="block font-medium text-slate-700 mb-1">
                Müşteri
              </label>
              <select
                id="q-customer"
                required
                value={customerId}
                onChange={(e) => setCustomerId(e.target.value)}
                className="w-full px-3 py-2 rounded-lg border border-slate-300 bg-white"
              >
                {customers.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.name}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label htmlFor="q-title" className="block font-medium text-slate-700 mb-1">
                Teklif başlığı
              </label>
              <input
                id="q-title"
                type="text"
                required
                value={title}
                onChange={(e) => setTitle(e.target.value)}
                className="w-full px-3 py-2 rounded-lg border border-slate-300"
              />
            </div>
            <div className="grid grid-cols-2 gap-2.5">
              <div>
                <label htmlFor="q-amount" className="block font-medium text-slate-700 mb-1">
                  Tutar (KDV hariç)
                </label>
                <input
                  id="q-amount"
                  type="text"
                  required
                  placeholder="450000"
                  value={amount}
                  onChange={(e) => setAmount(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-slate-300"
                />
              </div>
              <div>
                <label htmlFor="q-valid" className="block font-medium text-slate-700 mb-1">
                  Geçerlilik tarihi
                </label>
                <input
                  id="q-valid"
                  type="date"
                  value={validUntil}
                  onChange={(e) => setValidUntil(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-slate-300"
                />
              </div>
            </div>
            <div>
              <label htmlFor="q-note" className="block font-medium text-slate-700 mb-1">
                Kapsam notu (R0)
              </label>
              <input
                id="q-note"
                type="text"
                value={scopeNote}
                onChange={(e) => setScopeNote(e.target.value)}
                className="w-full px-3 py-2 rounded-lg border border-slate-300"
              />
            </div>
            <button
              type="submit"
              disabled={saving}
              className="w-full py-2 rounded-lg font-semibold text-white bg-[#1D64D8] disabled:opacity-60 cursor-pointer"
            >
              {saving ? 'Oluşturuluyor...' : 'Teklifi oluştur'}
            </button>
          </form>
        )}
      </div>
    </div>
  );
}
