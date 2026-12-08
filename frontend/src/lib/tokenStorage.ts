const REFRESH_TOKEN_KEY = 'sporthub_refresh_token';

/**
 * Access token is kept strictly in memory to reduce XSS exposure.
 * Refresh token uses sessionStorage for tab-scoped persistence in dev;
 * migrating refresh token to an HttpOnly cookie is recommended for production.
 */
let inMemoryAccessToken: string | null = null;

export const tokenStorage = {
  getAccessToken(): string | null {
    return inMemoryAccessToken;
  },

  setTokens(accessToken: string, refreshToken: string): void {
    inMemoryAccessToken = accessToken;
    window.sessionStorage.setItem(REFRESH_TOKEN_KEY, refreshToken);
  },

  getRefreshToken(): string | null {
    return window.sessionStorage.getItem(REFRESH_TOKEN_KEY);
  },

  clear(): void {
    inMemoryAccessToken = null;
    window.sessionStorage.removeItem(REFRESH_TOKEN_KEY);
  },
};
