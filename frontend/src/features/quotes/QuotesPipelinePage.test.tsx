import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { AuthenticatedUser } from '../../shared/api/authClient';
import type { CustomerDto, QuotesPipelineDto } from '../../shared/api/quotesClient';
import { QuotesPipelinePage } from './QuotesPipelinePage';

afterEach(() => {
  cleanup();
});

const SALES_USER: AuthenticatedUser = {
  userId: 'u-1',
  organizationId: 'org-1',
  organizationName: 'Boreas Mühendislik',
  currency: 'TRY',
  fiscalYearStartMonth: 1,
  fullName: 'Aslı Demir',
  email: 'asli@boreas.com',
  role: 'Sales',
  roleDisplayName: 'Satış',
  authProvider: 'Local',
};

const FINANCE_USER: AuthenticatedUser = {
  ...SALES_USER,
  userId: 'u-2',
  fullName: 'Murat Kaya',
  role: 'Finance',
  roleDisplayName: 'Finans',
};

const CUSTOMERS: CustomerDto[] = [
  {
    id: 'c-1',
    name: 'Vega Lojistik',
    contactInfo: null,
    tags: ['VIP'],
    createdAtUtc: '2026-12-01T00:00:00Z',
  },
];

const POPULATED_PIPELINE: QuotesPipelineDto = {
  summary: {
    openTotalAmount: 395000,
    openCount: 1,
    wonCount: 1,
    wonTotalAmount: 285000,
    lostCount: 1,
    lostTotalAmount: 340000,
    winRateByCountPercent: 50,
    winRateByAmountPercent: 45.6,
  },
  quotes: [
    {
      id: 'q-1',
      quoteNumber: 'TKF-2026-001',
      customerId: 'c-1',
      customerName: 'Vega Lojistik',
      ownerUserId: 'u-1',
      ownerUserName: 'Aslı Demir',
      title: 'Depo Otomasyon Sistemi',
      status: 'InRevision',
      statusDisplayName: 'REVİZYONDA',
      currentAmount: 395000,
      currentRevisionNumber: 1,
      currentRevisionLabel: 'R1',
      ageDays: 12,
      validUntil: null,
      lossReason: null,
      lossReasonDisplayName: null,
      createdAtUtc: '2026-12-01T00:00:00Z',
      closedAtUtc: null,
      revisions: [
        {
          id: 'r-0',
          revisionNumber: 0,
          revisionLabel: 'R0',
          amount: 450000,
          scopeNote: 'İlk teklif',
          createdAtUtc: '2026-12-01T00:00:00Z',
        },
        {
          id: 'r-1',
          revisionNumber: 1,
          revisionLabel: 'R1',
          amount: 395000,
          scopeNote: 'İndirimli',
          createdAtUtc: '2026-12-05T00:00:00Z',
        },
      ],
    },
  ],
};

describe('QuotesPipelinePage', () => {
  it('renders loading, empty, error with retry, and populated pipeline with revision chain', async () => {
    const user = userEvent.setup();

    // 1. Loading
    render(
      <QuotesPipelinePage
        user={SALES_USER}
        onNavigate={vi.fn()}
        onLogout={vi.fn()}
        loadPipeline={() => new Promise(() => {})}
        loadCustomers={() => new Promise(() => {})}
      />,
    );
    expect(screen.getByText('Teklif hattı yükleniyor...')).toBeInTheDocument();
    cleanup();

    // 2. Empty
    render(
      <QuotesPipelinePage
        user={SALES_USER}
        onNavigate={vi.fn()}
        onLogout={vi.fn()}
        loadPipeline={vi.fn().mockResolvedValue({
          summary: {
            openTotalAmount: 0,
            openCount: 0,
            wonCount: 0,
            wonTotalAmount: 0,
            lostCount: 0,
            lostTotalAmount: 0,
            winRateByCountPercent: null,
            winRateByAmountPercent: null,
          },
          quotes: [],
        })}
        loadCustomers={vi.fn().mockResolvedValue([])}
      />,
    );
    expect(await screen.findByText('Henüz teklif bulunmuyor')).toBeInTheDocument();
    cleanup();

    // 3. Error + Retry -> Populated with revision chain
    const loadPipeline = vi
      .fn()
      .mockRejectedValueOnce(new Error('Bağlantı hatası'))
      .mockResolvedValueOnce(POPULATED_PIPELINE);

    render(
      <QuotesPipelinePage
        user={SALES_USER}
        onNavigate={vi.fn()}
        onLogout={vi.fn()}
        loadPipeline={loadPipeline}
        loadCustomers={vi.fn().mockResolvedValue(CUSTOMERS)}
      />,
    );

    expect(await screen.findByRole('alert')).toHaveTextContent('Teklif hattı yüklenemedi');
    await user.click(screen.getByRole('button', { name: 'Tekrar dene' }));

    expect(await screen.findByText('TKF-2026-001 — REVİZYON GEÇMİŞİ')).toBeInTheDocument();
    expect(screen.getByText('İlk teklif')).toBeInTheDocument();
    expect(screen.getByText('İndirimli')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: '+ Yeni Teklif' })).toBeInTheDocument();

    // Keyboard accessibility on table row & persistent status filter
    const row = screen.getByText('Depo Otomasyon Sistemi').closest('tr')!;
    expect(row).toHaveAttribute('tabindex', '0');
    row.focus();
    await user.keyboard('{Enter}');
    expect(row).toHaveAttribute('aria-selected', 'true');
    expect(screen.getByLabelText('Durum:')).toBeInTheDocument();
  });

  it('renders read-only banner and hides write actions for Finance and Viewer', async () => {
    const viewerUser: AuthenticatedUser = {
      ...FINANCE_USER,
      userId: 'u-3',
      fullName: 'Deniz Akın',
      role: 'Viewer',
      roleDisplayName: 'Görüntüleyici',
    };

    for (const readOnlyUser of [FINANCE_USER, viewerUser]) {
      render(
        <QuotesPipelinePage
          user={readOnlyUser}
          onNavigate={vi.fn()}
          onLogout={vi.fn()}
          loadPipeline={vi.fn().mockResolvedValue(POPULATED_PIPELINE)}
          loadCustomers={vi.fn().mockResolvedValue(CUSTOMERS)}
        />,
      );

      expect(await screen.findByRole('status')).toHaveTextContent('Salt okunur görünüm');
      expect(screen.queryByRole('button', { name: '+ Yeni Teklif' })).not.toBeInTheDocument();
      expect(screen.queryByRole('button', { name: '+ Revizyon Ekle' })).not.toBeInTheDocument();
      cleanup();
    }
  });
});
