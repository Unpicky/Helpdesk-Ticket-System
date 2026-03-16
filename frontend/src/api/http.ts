import axios from 'axios';
import { loadSession } from '@/auth/sessionStorage';

export const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL?.trim() || 'http://localhost:5204';

export const http = axios.create({
  baseURL: API_BASE_URL,
  timeout: 15000,
  headers: {
    'Content-Type': 'application/json'
  }
});

http.interceptors.request.use((config) => {
  const session = loadSession();

  if (session?.accessToken) {
    config.headers.Authorization = `Bearer ${session.accessToken}`;
  }

  return config;
});

export function toApiError(error: unknown): string {
  if (axios.isAxiosError(error)) {
    const payload = error.response?.data as { error?: string } | undefined;

    if (payload?.error) {
      return payload.error;
    }

    if (typeof error.response?.data === 'string') {
      return error.response.data;
    }

    if (error.response?.status === 401) {
      return 'Unauthorized.';
    }

    if (error.response?.status === 403) {
      return 'Forbidden.';
    }

    return error.message;
  }

  return 'Unexpected error.';
}
