import { useCallback, useEffect, useState, type FormEvent } from 'react';
import {
  authClient,
  type AuthenticatedUser,
  type OrganizationUser,
  type UserRole,
} from '../../shared/api/authClient';
import { AppShell, type ActivePage } from '../../shared/layout/AppShell';

interface SettingsPageProps {
  user: AuthenticatedUser;
  onNavigate: (page: ActivePage) => void;
  onLogout: () => void;
  loadUsers?: () => Promise<OrganizationUser[]>;
  createUser?: (payload: {
    fullName: string;
    email: string;
    role: UserRole;
    password: string;
  }) => Promise<OrganizationUser>;
  changeRole?: (userId: string, role: UserRole) => Promise<OrganizationUser>;
}

const ROLE_OPTIONS: readonly { value: UserRole; label: string }[] = [
  { value: 'Owner', label: 'Sahip' },
  { value: 'Sales', label: 'Satış' },
  { value: 'Finance', label: 'Finans' },
  { value: 'Viewer', label: 'Görüntüleyici' },
];

export function SettingsPage({
  user,
  onNavigate,
  onLogout,
  loadUsers = authClient.listUsers,
  createUser = authClient.addUser,
  changeRole = authClient.updateUserRole,
}: SettingsPageProps) {
  const isOwner = user.role === 'Owner';
  const [users, setUsers] = useState<OrganizationUser[]>([]);
  const [loading, setLoading] = useState(isOwner);
  const [error, setError] = useState<string | null>(null);
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [role, setRole] = useState<UserRole>('Sales');
  const [password, setPassword] = useState('');
  const [saving, setSaving] = useState(false);

  const refreshUsers = useCallback(async () => {
    if (!isOwner) {
      return;
    }
    setLoading(true);
    setError(null);
    try {
      const list = await loadUsers();
      setUsers(list);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Kullanıcı listesi yüklenemedi.');
    } finally {
      setLoading(false);
    }
  }, [isOwner, loadUsers]);

  useEffect(() => {
    void refreshUsers();
  }, [refreshUsers]);

  const handleAddUser = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);
    setSaving(true);
    try {
      const created = await createUser({ fullName, email, role, password });
      setUsers((prev) => [...prev, created]);
      setFullName('');
      setEmail('');
      setPassword('');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Kullanıcı eklenemedi.');
    } finally {
      setSaving(false);
    }
  };

  const handleRoleChange = async (userId: string, newRole: UserRole) => {
    setError(null);
    try {
      const updated = await changeRole(userId, newRole);
      setUsers((prev) => prev.map((u) => (u.id === userId ? updated : u)));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Rol güncellenemedi.');
    }
  };

  return (
    <AppShell activePage="settings" onNavigate={onNavigate} user={user} onLogout={onLogout}>
      <div className="space-y-6 max-w-5xl">
        {!isOwner ? (
          <section
            role="alert"
            className="rounded-xl border border-amber-300 bg-amber-50 p-6 max-w-xl space-y-2"
          >
            <h1 className="text-sm font-bold text-amber-950">
              Bu bölüm yalnızca Kurum Sahibi yetkisine açıktır
            </h1>
            <p className="text-xs text-amber-900 leading-relaxed">
              Mevcut rolünüz ({user.roleDisplayName}) kurum ayarlarını ve kullanıcı yetkilerini
              değiştirmeye izin vermez.
            </p>
          </section>
        ) : (
          <>
            <section className="rounded-xl bg-white border border-slate-200 p-5 flex flex-wrap items-center justify-between gap-4">
              <div>
                <div className="text-xs font-semibold text-slate-500">KURUM BİLGİLERİ</div>
                <h1 className="text-lg font-bold text-slate-900 mt-1">{user.organizationName}</h1>
                <p className="text-xs text-slate-500 mt-0.5">
                  Para birimi: {user.currency} · Mali yıl başlangıcı: {user.fiscalYearStartMonth}.
                  ay · KDV hariç
                </p>
              </div>
              <span className="px-3 py-1 rounded-full text-xs font-medium bg-emerald-50 text-emerald-800 border border-emerald-200">
                İzole Kiracı Aktif
              </span>
            </section>

            {error && (
              <div
                role="alert"
                className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-xs text-red-800"
              >
                {error}
              </div>
            )}

            <div className="grid grid-cols-1 lg:grid-cols-3 gap-5">
              <section className="lg:col-span-2 rounded-xl bg-white border border-slate-200 p-5 space-y-3">
                <div className="flex items-center justify-between">
                  <h2 className="text-sm font-bold text-slate-900">
                    Ekip Üyeleri ({users.length})
                  </h2>
                  <span className="text-xs text-slate-500">En az 1 Sahip zorunlu</span>
                </div>

                {loading ? (
                  <p className="text-xs text-slate-500 py-4">Ekip üyeleri yükleniyor...</p>
                ) : (
                  <div className="overflow-x-auto">
                    <table className="w-full text-xs text-left border-collapse">
                      <thead>
                        <tr className="border-b border-slate-200 text-slate-500">
                          <th className="py-2 pr-3">Ad Soyad</th>
                          <th className="py-2 pr-3">E-posta</th>
                          <th className="py-2">Rol</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-slate-100">
                        {users.map((member) => (
                          <tr key={member.id}>
                            <td className="py-2.5 pr-3 font-medium text-slate-900">
                              {member.fullName}
                            </td>
                            <td className="py-2.5 pr-3 text-slate-600">{member.email}</td>
                            <td className="py-2.5">
                              <select
                                aria-label={`${member.fullName} rolü`}
                                value={member.role}
                                onChange={(e) =>
                                  void handleRoleChange(member.id, e.target.value as UserRole)
                                }
                                className="px-2 py-1 rounded border border-slate-300 bg-white text-xs"
                              >
                                {ROLE_OPTIONS.map((opt) => (
                                  <option key={opt.value} value={opt.value}>
                                    {opt.label}
                                  </option>
                                ))}
                              </select>
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </section>

              <section className="rounded-xl bg-white border border-slate-200 p-5 space-y-3">
                <h2 className="text-sm font-bold text-slate-900">Yeni Kullanıcı Ekle</h2>
                <form onSubmit={(e) => void handleAddUser(e)} className="space-y-3 text-xs">
                  <div>
                    <label htmlFor="add-name" className="block font-medium text-slate-700 mb-1">
                      Ad Soyad
                    </label>
                    <input
                      id="add-name"
                      type="text"
                      required
                      value={fullName}
                      onChange={(e) => setFullName(e.target.value)}
                      className="w-full px-3 py-2 rounded-lg border border-slate-300"
                    />
                  </div>
                  <div>
                    <label htmlFor="add-email" className="block font-medium text-slate-700 mb-1">
                      E-posta
                    </label>
                    <input
                      id="add-email"
                      type="email"
                      required
                      value={email}
                      onChange={(e) => setEmail(e.target.value)}
                      className="w-full px-3 py-2 rounded-lg border border-slate-300"
                    />
                  </div>
                  <div>
                    <label htmlFor="add-role" className="block font-medium text-slate-700 mb-1">
                      Rol
                    </label>
                    <select
                      id="add-role"
                      value={role}
                      onChange={(e) => setRole(e.target.value as UserRole)}
                      className="w-full px-3 py-2 rounded-lg border border-slate-300 bg-white"
                    >
                      {ROLE_OPTIONS.map((opt) => (
                        <option key={opt.value} value={opt.value}>
                          {opt.label}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div>
                    <label htmlFor="add-password" className="block font-medium text-slate-700 mb-1">
                      İlk parola
                    </label>
                    <input
                      id="add-password"
                      type="password"
                      required
                      value={password}
                      onChange={(e) => setPassword(e.target.value)}
                      className="w-full px-3 py-2 rounded-lg border border-slate-300"
                    />
                  </div>
                  <button
                    type="submit"
                    disabled={saving}
                    className="w-full py-2 rounded-lg font-semibold text-white bg-[#1D64D8] disabled:opacity-60 cursor-pointer"
                  >
                    {saving ? 'Ekleniyor...' : 'Kullanıcıyı ekle'}
                  </button>
                </form>
              </section>
            </div>
          </>
        )}
      </div>
    </AppShell>
  );
}
