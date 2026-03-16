import { STORAGE_KEYS } from '@/constants/storage';
import type { AuthSession } from '@/types/auth';

export function loadSession(): AuthSession | null {
  const raw = localStorage.getItem(STORAGE_KEYS.authSession);

  if (!raw) {
    return null;
  }

  try {
    const parsed = JSON.parse(raw) as AuthSession;

    if (!parsed?.accessToken || !parsed?.expiresAtUtc) {
      return null;
    }

    return parsed;
  } catch {
    return null;
  }
}

export function saveSession(session: AuthSession): void {
  localStorage.setItem(STORAGE_KEYS.authSession, JSON.stringify(session));
}

export function clearSession(): void {
  localStorage.removeItem(STORAGE_KEYS.authSession);
}
