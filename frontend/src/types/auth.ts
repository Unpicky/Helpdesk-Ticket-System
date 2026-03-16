export type UserRole = 'Requester' | 'Agent' | 'Admin';

export interface AuthTokenResponse {
  userId: string;
  email: string;
  role: UserRole;
  accessToken: string;
  expiresAtUtc: string;
}

export interface AuthSession extends AuthTokenResponse {}
