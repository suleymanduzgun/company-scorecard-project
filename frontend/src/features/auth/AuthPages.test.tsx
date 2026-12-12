import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { AuthenticatedUser } from '../../shared/api/authClient';
import { AppShell } from '../../shared/layout/AppShell';
import { LoginPage } from './LoginPage';
import { RegisterPage } from './RegisterPage';

afterEach(() => {
  cleanup();
});

const OWNER_USER: AuthenticatedUser = {
  userId: 'u-1',
  organizationId: 'org-1',
  organizationName: 'Boreas Mühendislik',
  currency: 'TRY',
  fiscalYearStartMonth: 1,
  fullName: 'Selim Boreas',
  email: 'selim@boreas.com.tr',
  role: 'Owner',
  roleDisplayName: 'Sahip',
  authProvider: 'Local',
};

describe('AuthPages', () => {
  it('renders login with email and OAuth buttons, error alert, loading state, and topbar logout', async () => {
    const user = userEvent.setup();
    let rejectPending: (reason?: unknown) => void = () => {};
    const submitLogin = vi.fn(
      () =>
        new Promise<AuthenticatedUser>((_, reject) => {
          rejectPending = reject;
        }),
    );

    render(
      <LoginPage onSuccess={vi.fn()} onSwitchToRegister={vi.fn()} submitLogin={submitLogin} />,
    );

    expect(screen.getByRole('link', { name: /Google ile giriş/i })).toHaveAttribute(
      'href',
      '/api/v1/auth/oauth/google/start',
    );
    expect(screen.getByRole('link', { name: /Microsoft ile giriş/i })).toHaveAttribute(
      'href',
      '/api/v1/auth/oauth/microsoft/start',
    );

    await user.type(screen.getByLabelText('E-posta'), 'selim@boreas.com.tr');
    await user.type(screen.getByLabelText('Parola'), 'Yanlis123');
    await user.click(screen.getByRole('button', { name: 'Giriş yap' }));

    const loadingButton = screen.getByRole('button', { name: 'Giriş yapılıyor...' });
    expect(loadingButton).toBeDisabled();

    rejectPending(new Error('E-posta veya parola hatalı.'));
    expect(await screen.findByRole('alert')).toHaveTextContent('E-posta veya parola hatalı.');

    cleanup();

    render(<RegisterPage onSuccess={vi.fn()} onSwitchToLogin={vi.fn()} />);
    expect(screen.getByLabelText('Kurum adı')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Kurumu oluştur ve başla' })).toBeInTheDocument();

    cleanup();

    const onLogout = vi.fn();
    render(
      <AppShell user={OWNER_USER} onNavigate={vi.fn()} onLogout={onLogout}>
        <div>İçerik</div>
      </AppShell>,
    );

    expect(screen.getByText('Selim Boreas')).toBeInTheDocument();
    expect(screen.getByText('Sahip')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Çıkış yap' }));
    expect(onLogout).toHaveBeenCalledTimes(1);
  });
});
