import { useState } from 'react';
import { AuthProvider, useAuth } from './features/auth/AuthContext';
import { CompleteOrgPage } from './features/auth/CompleteOrgPage';
import { LoginPage } from './features/auth/LoginPage';
import { RegisterPage } from './features/auth/RegisterPage';
import { QuotesPipelinePage } from './features/quotes/QuotesPipelinePage';
import { ScorecardHomePage } from './features/scorecard/ScorecardHomePage';
import { SettingsPage } from './features/settings/SettingsPage';
import type { ActivePage } from './shared/layout/AppShell';

function AppContent() {
  const { user, loading, setAuthenticatedUser, logout } = useAuth();
  const [activePage, setActivePage] = useState<ActivePage>('scorecard');

  const params = new URLSearchParams(window.location.search);
  const initialAuthMode = params.get('oauth') === 'complete-org' ? 'complete-org' : 'login';
  const initialAuthError = params.get('authError');

  const [authMode, setAuthMode] = useState<'login' | 'register' | 'complete-org'>(initialAuthMode);

  if (loading) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-slate-50 text-sm text-slate-600">
        Oturum kontrol ediliyor...
      </div>
    );
  }

  if (!user) {
    if (authMode === 'complete-org') {
      return (
        <CompleteOrgPage
          onSuccess={(u) => {
            window.history.replaceState({}, '', '/');
            setAuthenticatedUser(u);
          }}
          onCancel={() => {
            window.history.replaceState({}, '', '/');
            setAuthMode('login');
          }}
        />
      );
    }

    if (authMode === 'register') {
      return (
        <RegisterPage
          onSuccess={(u) => setAuthenticatedUser(u)}
          onSwitchToLogin={() => setAuthMode('login')}
        />
      );
    }

    return (
      <LoginPage
        initialError={initialAuthError}
        onSuccess={(u) => {
          window.history.replaceState({}, '', '/');
          setAuthenticatedUser(u);
        }}
        onSwitchToRegister={() => setAuthMode('register')}
      />
    );
  }

  if (activePage === 'quotes') {
    return (
      <QuotesPipelinePage user={user} onNavigate={setActivePage} onLogout={() => void logout()} />
    );
  }

  if (activePage === 'settings') {
    return <SettingsPage user={user} onNavigate={setActivePage} onLogout={() => void logout()} />;
  }

  return (
    <ScorecardHomePage user={user} onNavigate={setActivePage} onLogout={() => void logout()} />
  );
}

export function App() {
  return (
    <AuthProvider>
      <AppContent />
    </AuthProvider>
  );
}
