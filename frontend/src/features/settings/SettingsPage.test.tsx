import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { AuthenticatedUser, OrganizationUser } from '../../shared/api/authClient';
import { SettingsPage } from './SettingsPage';

afterEach(() => {
  cleanup();
});

const OWNER: AuthenticatedUser = {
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

const VIEWER: AuthenticatedUser = {
  ...OWNER,
  userId: 'u-2',
  fullName: 'Deniz Akın',
  email: 'deniz@ortak.com',
  role: 'Viewer',
  roleDisplayName: 'Görüntüleyici',
};

const TEAM: OrganizationUser[] = [
  {
    id: 'u-1',
    fullName: 'Selim Boreas',
    email: 'selim@boreas.com.tr',
    role: 'Owner',
    roleDisplayName: 'Sahip',
    authProvider: 'Local',
    createdAtUtc: '2026-12-12T09:00:00Z',
  },
];

describe('SettingsPage', () => {
  it('renders org and user management for owner and forbidden alert for non-owner', async () => {
    const user = userEvent.setup();
    const loadUsers = vi.fn().mockResolvedValue(TEAM);
    const createUser = vi.fn().mockResolvedValue({
      id: 'u-3',
      fullName: 'Aslı Demir',
      email: 'asli@boreas.com.tr',
      role: 'Sales',
      roleDisplayName: 'Satış',
      authProvider: 'Local',
      createdAtUtc: '2026-12-12T09:10:00Z',
    });

    render(
      <SettingsPage
        user={OWNER}
        onNavigate={vi.fn()}
        onLogout={vi.fn()}
        loadUsers={loadUsers}
        createUser={createUser}
        changeRole={vi.fn()}
      />,
    );

    expect(await screen.findByText('Ekip Üyeleri (1)')).toBeInTheDocument();
    await user.type(screen.getByLabelText('Ad Soyad'), 'Aslı Demir');
    await user.type(screen.getByLabelText('E-posta'), 'asli@boreas.com.tr');
    await user.type(screen.getByLabelText('İlk parola'), 'Parola123');
    await user.click(screen.getByRole('button', { name: 'Kullanıcıyı ekle' }));

    expect(createUser).toHaveBeenCalledTimes(1);
    expect(await screen.findByText('Aslı Demir')).toBeInTheDocument();

    cleanup();

    render(
      <SettingsPage user={VIEWER} onNavigate={vi.fn()} onLogout={vi.fn()} loadUsers={vi.fn()} />,
    );

    expect(screen.getByRole('alert')).toHaveTextContent(
      'Bu bölüm yalnızca Kurum Sahibi yetkisine açıktır',
    );
    expect(screen.queryByRole('button', { name: 'Kullanıcıyı ekle' })).not.toBeInTheDocument();
  });
});
