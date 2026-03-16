import { http } from '@/api/http';
import type { AuthTokenResponse } from '@/types/auth';

export const authApi = {
  async login(email: string, password: string): Promise<AuthTokenResponse> {
    const { data } = await http.post<AuthTokenResponse>('/api/auth/login', {
      email,
      password
    });

    return data;
  },

  async register(email: string, password: string): Promise<AuthTokenResponse> {
    const { data } = await http.post<AuthTokenResponse>('/api/auth/register', {
      email,
      password
    });

    return data;
  }
};
