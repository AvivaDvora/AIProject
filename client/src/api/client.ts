import axios, { AxiosError } from 'axios';
import type { ApiErrorBody } from '../types';
import { ApiError } from './errors';

const TOKEN_KEY = 'fh_token';

export const tokenStore = {
  get: (): string | null => sessionStorage.getItem(TOKEN_KEY),
  set: (token: string): void => sessionStorage.setItem(TOKEN_KEY, token),
  clear: (): void => sessionStorage.removeItem(TOKEN_KEY),
};

export const http = axios.create({
  baseURL: '/api',
  headers: { 'Content-Type': 'application/json' },
});

http.interceptors.request.use((config) => {
  const token = tokenStore.get();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

http.interceptors.response.use(
  (response) => response,
  (error: AxiosError<ApiErrorBody>) => {
    if (error.response) {
      const status = error.response.status;
      const body = error.response.data ?? { code: 'INTERNAL_ERROR', message: 'שגיאה' };
      if (status === 401 && !window.location.pathname.startsWith('/login')) {
        tokenStore.clear();
      }
      return Promise.reject(new ApiError(status, body));
    }
    return Promise.reject(new ApiError(0, { code: 'NETWORK_ERROR', message: 'שגיאת רשת' }));
  },
);
