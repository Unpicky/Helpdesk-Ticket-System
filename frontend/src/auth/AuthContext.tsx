import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { authApi } from '@/api/authApi';
import { clearSession, loadSession, saveSession } from '@/auth/sessionStorage';
import type { AuthSession, UserRole } from '@/types/auth';

interface AuthContextValue {
  session: AuthSession | null;
  isAuthenticated: boolean;
  login: (email: string, password: string) => Promise<void>;
  register: (email: string, password: string) => Promise<void>;
  logout: () => void;
  hasRole: (...roles: UserRole[]) => boolean;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

function isExpired(session: AuthSession): boolean {
  return new Date(session.expiresAtUtc).getTime() <= Date.now();
}

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [session, setSession] = useState<AuthSession | null>(null);

  useEffect(() => {
    const current = loadSession();

    if (!current || isExpired(current)) {
      clearSession();
      setSession(null);
      return;
    }

    setSession(current);
  }, []);

  const applySession = useCallback((next: AuthSession) => {
    saveSession(next);
    setSession(next);
  }, []);

  const login = useCallback(async (email: string, password: string) => {
    const response = await authApi.login(email, password);
    applySession(response);
  }, [applySession]);

  const register = useCallback(async (email: string, password: string) => {
    const response = await authApi.register(email, password);
    applySession(response);
  }, [applySession]);

  const logout = useCallback(() => {
    clearSession();
    setSession(null);
  }, []);

  const hasRole = useCallback((...roles: UserRole[]) => {
    if (!session) {
      return false;
    }

    if (roles.length === 0) {
      return true;
    }

    return roles.includes(session.role);
  }, [session]);

  const value = useMemo<AuthContextValue>(() => ({
    session,
    isAuthenticated: !!session,
    login,
    register,
    logout,
    hasRole
  }), [session, login, register, logout, hasRole]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);

  if (!context) {
    throw new Error('useAuth must be used within AuthProvider.');
  }

  return context;
}
