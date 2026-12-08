import axios, { type AxiosError, type InternalAxiosRequestConfig } from 'axios';
import { tokenStorage } from './tokenStorage';

export interface ProblemDetailsPayload {
  status?: number;
  title?: string;
  detail?: string;
  code?: string;
  errors?: Record<string, string[]>;
}

export class ApiError extends Error {
  public readonly status: number;
  public readonly code: string;
  public readonly fieldErrors: Record<string, string[]>;

  constructor(
    status: number,
    code: string,
    message: string,
    fieldErrors: Record<string, string[]> = {},
  ) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
    this.fieldErrors = fieldErrors;
  }
}

interface RetryableRequestConfig extends InternalAxiosRequestConfig {
  _retry?: boolean;
}

const baseURL = import.meta.env.VITE_API_BASE_URL ?? '';

export const http = axios.create({
  baseURL,
  timeout: 15_000,
});

let onUnauthorizedCallback: (() => void) | null = null;
let activeRefreshPromise: Promise<string | null> | null = null;

export function setOnUnauthorized(callback: (() => void) | null): void {
  onUnauthorizedCallback = callback;
}

function normalizeError(error: unknown): ApiError {
  if (error instanceof ApiError) {
    return error;
  }

  if (axios.isAxiosError(error)) {
    const axiosErr = error as AxiosError<ProblemDetailsPayload>;
    const status = axiosErr.response?.status ?? 0;
    const data = axiosErr.response?.data;
    const code = data?.code ?? (status === 0 ? 'network.error' : 'http.error');
    const message =
      data?.detail ??
      data?.title ??
      (status === 0 ? 'Không thể kết nối tới máy chủ.' : 'Đã xảy ra lỗi khi xử lý yêu cầu.');

    return new ApiError(status, code, message, data?.errors ?? {});
  }

  return new ApiError(0, 'unknown.error', 'Đã xảy ra lỗi không xác định.');
}

async function refreshAccessTokenSingleFlight(): Promise<string | null> {
  if (activeRefreshPromise) {
    return activeRefreshPromise;
  }

  const refreshToken = tokenStorage.getRefreshToken();
  if (!refreshToken) {
    return null;
  }

  activeRefreshPromise = (async () => {
    try {
      const response = await axios.post<{
        accessToken: string;
        refreshToken: string;
      }>(`${baseURL}/api/v1/auth/refresh`, { refreshToken }, { timeout: 15_000 });

      tokenStorage.setTokens(response.data.accessToken, response.data.refreshToken);
      return response.data.accessToken;
    } catch {
      tokenStorage.clear();
      onUnauthorizedCallback?.();
      return null;
    } finally {
      activeRefreshPromise = null;
    }
  })();

  return activeRefreshPromise;
}

http.interceptors.request.use((config) => {
  const token = tokenStorage.getAccessToken();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }

  config.headers['Accept-Language'] = 'vi';
  config.headers['X-Correlation-Id'] = crypto.randomUUID();
  return config;
});

http.interceptors.response.use(
  (response) => response,
  async (error: unknown) => {
    if (!axios.isAxiosError(error) || !error.config) {
      return Promise.reject(normalizeError(error));
    }

    const originalRequest = error.config as RetryableRequestConfig;
    const isAuthEndpoint =
      originalRequest.url?.includes('/api/v1/auth/login') ||
      originalRequest.url?.includes('/api/v1/auth/register') ||
      originalRequest.url?.includes('/api/v1/auth/refresh');

    if (error.response?.status === 401 && !originalRequest._retry && !isAuthEndpoint) {
      originalRequest._retry = true;
      const newToken = await refreshAccessTokenSingleFlight();
      if (newToken) {
        originalRequest.headers.Authorization = `Bearer ${newToken}`;
        return http(originalRequest);
      }
    }

    return Promise.reject(normalizeError(error));
  },
);
