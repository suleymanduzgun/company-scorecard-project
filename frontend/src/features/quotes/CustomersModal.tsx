import { useState, type FormEvent } from 'react';
import type { CustomerDto } from '../../shared/api/quotesClient';

interface CustomersModalProps {
  customers: CustomerDto[];
  onCreate: (payload: { name: string; contactInfo?: string; tags?: string[] }) => Promise<void>;
  onClose: () => void;
}

export function CustomersModal({ customers, onCreate, onClose }: CustomersModalProps) {
  const [name, setName] = useState('');
  const [contactInfo, setContactInfo] = useState('');
  const [tagsRaw, setTagsRaw] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);
    setSaving(true);
    try {
      const tags = tagsRaw
        .split(',')
        .map((t) => t.trim())
        .filter((t) => t.length > 0);
      await onCreate({ name, contactInfo: contactInfo || undefined, tags });
      setName('');
      setContactInfo('');
      setTagsRaw('');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Müşteri eklenemedi.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div
      role="dialog"
      aria-modal="true"
      aria-label="Müşteri yönetimi"
      className="fixed inset-0 z-30 bg-slate-900/40 flex items-center justify-center p-4"
    >
      <div className="bg-white rounded-xl border border-slate-200 max-w-lg w-full p-5 space-y-4 shadow-lg">
        <div className="flex items-center justify-between">
          <h2 className="text-sm font-bold text-slate-900">Müşteriler ({customers.length})</h2>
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

        <form onSubmit={(e) => void handleSubmit(e)} className="space-y-2.5 text-xs">
          <div>
            <label htmlFor="cust-name" className="block font-medium text-slate-700 mb-1">
              Müşteri unvanı
            </label>
            <input
              id="cust-name"
              type="text"
              required
              value={name}
              onChange={(e) => setName(e.target.value)}
              className="w-full px-3 py-2 rounded-lg border border-slate-300"
            />
          </div>
          <div>
            <label htmlFor="cust-contact" className="block font-medium text-slate-700 mb-1">
              İletişim (isteğe bağlı)
            </label>
            <input
              id="cust-contact"
              type="text"
              value={contactInfo}
              onChange={(e) => setContactInfo(e.target.value)}
              className="w-full px-3 py-2 rounded-lg border border-slate-300"
            />
          </div>
          <div>
            <label htmlFor="cust-tags" className="block font-medium text-slate-700 mb-1">
              Etiketler (virgülle)
            </label>
            <input
              id="cust-tags"
              type="text"
              placeholder="VIP, Üretim"
              value={tagsRaw}
              onChange={(e) => setTagsRaw(e.target.value)}
              className="w-full px-3 py-2 rounded-lg border border-slate-300"
            />
          </div>
          <button
            type="submit"
            disabled={saving}
            className="w-full py-2 rounded-lg font-semibold text-white bg-[#1D64D8] disabled:opacity-60 cursor-pointer"
          >
            {saving ? 'Kaydediliyor...' : 'Müşteri ekle'}
          </button>
        </form>

        <div className="max-h-48 overflow-y-auto divide-y divide-slate-100 border-t border-slate-200 pt-2 text-xs">
          {customers.length === 0 ? (
            <p className="text-slate-500 py-2">Henüz müşteri kaydı yok.</p>
          ) : (
            customers.map((c) => (
              <div key={c.id} className="py-2 flex items-center justify-between gap-2">
                <div>
                  <div className="font-medium text-slate-900">{c.name}</div>
                  {c.contactInfo && <div className="text-slate-500">{c.contactInfo}</div>}
                </div>
                <div className="flex gap-1">
                  {c.tags.map((tag) => (
                    <span key={tag} className="px-1.5 py-0.5 rounded bg-slate-100 text-slate-600">
                      {tag}
                    </span>
                  ))}
                </div>
              </div>
            ))
          )}
        </div>
      </div>
    </div>
  );
}
