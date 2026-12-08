import { http } from '../../../lib/http';
import type { AuthResponse, CurrentUserDto, LoginPayload, RegisterPayload } from '../types';

export const authApi = {
  async login(payload: LoginPayload, signal?: AbortSignal): Promise<AuthResponse> {
    const response = await http.post<AuthResponse>('/api/v1/auth/login', payload, { signal });
    return response.data;
  },

  async register(payload: RegisterPayload, signal?: AbortSignal): Promise<AuthResponse> {
    const response = await http.post<AuthResponse>('/api/v1/auth/register', payload, { signal });
    return response.data;
  },

  async refresh(refreshToken: string, signal?: AbortSignal): Promise<AuthResponse> {
    const response = await http.post<AuthResponse>(
      '/api/v1/auth/refresh',
      { refreshToken },
      { signal },
    );
    return response.data;
  },

  async logout(refreshToken: string): Promise<void> {
    await http.post('/api/v1/auth/logout', { refreshToken });
  },

  async getCurrentUser(signal?: AbortSignal): Promise<CurrentUserDto> {
    const response = await http.get<CurrentUserDto>('/api/v1/auth/me', { signal });
    return response.data;
  },
};
