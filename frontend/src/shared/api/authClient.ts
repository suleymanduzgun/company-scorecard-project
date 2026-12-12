import { apiRequest } from './httpClient';

export type UserRole = 'Owner' | 'Sales' | 'Finance' | 'Viewer';
export type AuthProvider = 'Local' | 'Google' | 'Microsoft';

export interface AuthenticatedUser {
  userId: string;
  organizationId: string;
  organizationName: string;
  currency: string;
  fiscalYearStartMonth: number;
  fullName: string;
  email: string;
  role: UserRole;
  roleDisplayName: string;
  authProvider: AuthProvider;
}

export interface OrganizationUser {
  id: string;
  fullName: string;
  email: string;
  role: UserRole;
  roleDisplayName: string;
  authProvider: AuthProvider;
  createdAtUtc: string;
}

export interface PendingOAuthIdentity {
  provider: string;
  email: string;
  fullName: string;
}

export const authClient = {
  getMe: (signal?: AbortSignal) => apiRequest<AuthenticatedUser>('/api/v1/auth/me', { signal }),

  login: (email: string, password: string) =>
    apiRequest<AuthenticatedUser>('/api/v1/auth/login', {
      method: 'POST',
      body: { email, password },
    }),

  register: (payload: {
    organizationName: string;
    currency: string;
    fiscalYearStartMonth: number;
    fullName: string;
    email: string;
    password: string;
  }) =>
    apiRequest<AuthenticatedUser>('/api/v1/auth/register', {
      method: 'POST',
      body: payload,
    }),

  logout: () => apiRequest<void>('/api/v1/auth/logout', { method: 'POST' }),

  getPendingOAuth: () => apiRequest<PendingOAuthIdentity>('/api/v1/auth/oauth/pending'),

  completeOAuthRegistration: (payload: {
    organizationName: string;
    currency: string;
    fiscalYearStartMonth: number;
    fullName: string;
  }) =>
    apiRequest<AuthenticatedUser>('/api/v1/auth/oauth/complete-registration', {
      method: 'POST',
      body: payload,
    }),

  listUsers: () => apiRequest<OrganizationUser[]>('/api/v1/users'),

  addUser: (payload: { fullName: string; email: string; role: UserRole; password: string }) =>
    apiRequest<OrganizationUser>('/api/v1/users', {
      method: 'POST',
      body: payload,
    }),

  updateUserRole: (userId: string, role: UserRole) =>
    apiRequest<OrganizationUser>(`/api/v1/users/${userId}/role`, {
      method: 'PATCH',
      body: { role },
    }),
};
