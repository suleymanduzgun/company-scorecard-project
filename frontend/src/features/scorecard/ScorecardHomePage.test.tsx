import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { HealthResponse } from '../../shared/api/healthClient';
import { ScorecardHomePage } from './ScorecardHomePage';

afterEach(() => {
  cleanup();
});

const HEALTHY_RESPONSE: HealthResponse = {
  status: 'ok',
  database: 'ok',
  checkedAtUtc: '2026-12-12T09:00:00Z',
};

describe('ScorecardHomePage', () => {
  it('renders navigation shell with active Karne, disabled upcoming items, and ready status', async () => {
    const loadHealth = vi.fn().mockResolvedValue(HEALTHY_RESPONSE);

    render(<ScorecardHomePage loadHealth={loadHealth} />);

    expect(await screen.findAllByText('Sistem hazır')).not.toHaveLength(0);

    const activeKarne = screen.getByRole('link', { name: 'Karne' });
    expect(activeKarne).toHaveAttribute('aria-current', 'page');

    for (const label of ['Teklif Hattı', 'İşler ve Gelir', 'Giderler', 'Hedefler', 'Ayarlar']) {
      const item = screen.getByText(label).closest('[role="link"]');
      expect(item).toHaveAttribute('aria-disabled', 'true');
    }
  });

  it('shows loading indicator before health check resolves', () => {
    const pendingHealth = vi.fn(() => new Promise<HealthResponse>(() => {}));

    render(<ScorecardHomePage loadHealth={pendingHealth} />);

    expect(screen.getByText('Sistem durumu kontrol ediliyor...')).toBeInTheDocument();
  });

  it('shows Turkish error message and retries health check when button clicked', async () => {
    const user = userEvent.setup();
    const loadHealth = vi
      .fn()
      .mockRejectedValueOnce(new Error('unreachable'))
      .mockResolvedValueOnce(HEALTHY_RESPONSE);

    render(<ScorecardHomePage loadHealth={loadHealth} />);

    expect(await screen.findByRole('alert')).toHaveTextContent('Sistem bağlantısı kurulamadı');

    const retryButton = screen.getByRole('button', { name: 'Tekrar dene' });
    await user.click(retryButton);

    expect(loadHealth).toHaveBeenCalledTimes(2);
    expect(await screen.findAllByText('Sistem hazır')).not.toHaveLength(0);
  });
});
