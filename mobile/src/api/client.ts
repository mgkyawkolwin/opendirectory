import { Platform } from 'react-native';
import { config } from '@/config';
import { useAuth } from '@/store/auth';
import { usePreferences } from '@/store/preferences';
import { storage } from '@/utils/storage';
import { ApiError } from './errors';
import type { AuthResponse } from './types';

type Query = Record<string, string | number | boolean | null | undefined>;

export interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';
  body?: unknown;
  query?: Query;
  /** Name of the screen requesting the data. Sent as X-Screen-Name so the API can log page activity. */
  screen?: string;
  /** Skip the Authorization header and the 401 refresh logic (used by the auth endpoints). */
  anonymous?: boolean;
  signal?: AbortSignal;
  /** Overrides the default request timeout (uploads need longer). */
  timeoutMs?: number;
}

const DEVICE_KEY = 'obd.deviceId';
let deviceId: string | null = null;

function randomId(): string {
  const g = globalThis as { crypto?: { randomUUID?: () => string } };
  if (g.crypto?.randomUUID) return g.crypto.randomUUID();
  return 'dev-' + Math.random().toString(36).slice(2) + Date.now().toString(36);
}

export async function getDeviceId(): Promise<string> {
  if (deviceId) return deviceId;
  let stored = await storage.get(DEVICE_KEY);
  if (!stored) {
    stored = randomId();
    await storage.set(DEVICE_KEY, stored);
  }
  deviceId = stored;
  return stored;
}

export function buildUrl(path: string, query?: Query): string {
  const url = `${config.apiUrl}${path}`;
  if (!query) return url;
  const parts: string[] = [];
  for (const [key, value] of Object.entries(query)) {
    if (value === undefined || value === null || value === '') continue;
    parts.push(`${encodeURIComponent(key)}=${encodeURIComponent(String(value))}`);
  }
  return parts.length ? `${url}?${parts.join('&')}` : url;
}

async function rawFetch(path: string, options: RequestOptions, token: string | null): Promise<Response> {
  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), options.timeoutMs ?? config.requestTimeoutMs);
  options.signal?.addEventListener('abort', () => controller.abort());

  const headers: Record<string, string> = {
    Accept: 'application/json',
    'Accept-Language': usePreferences.getState().language,
    'X-Device-Id': await getDeviceId(),
    'X-Platform': Platform.OS,
  };
  if (options.screen) headers['X-Screen-Name'] = options.screen;
  // FormData bodies set their own multipart Content-Type (with boundary).
  const isForm = typeof FormData !== 'undefined' && options.body instanceof FormData;
  if (options.body !== undefined && !isForm) headers['Content-Type'] = 'application/json';
  if (token && !options.anonymous) headers.Authorization = `Bearer ${token}`;

  try {
    return await fetch(buildUrl(path, options.query), {
      method: options.method ?? 'GET',
      headers,
      body: options.body === undefined ? undefined : isForm ? (options.body as FormData) : JSON.stringify(options.body),
      signal: controller.signal,
    });
  } catch (e) {
    throw new ApiError(0, 'NETWORK_ERROR', e instanceof Error ? e.message : 'Network error');
  } finally {
    clearTimeout(timeout);
  }
}

let refreshing: Promise<string | null> | null = null;

/** Exchanges the refresh token for a new session. Concurrent callers share one request. */
export function refreshSession(): Promise<string | null> {
  if (refreshing) return refreshing;

  refreshing = (async () => {
    const { refreshToken, setSession, clear } = useAuth.getState();
    if (!refreshToken) return null;
    try {
      const response = await rawFetch(
        '/auth/refresh',
        { method: 'POST', body: { refreshToken }, anonymous: true },
        null,
      );
      if (!response.ok) {
        // Only an explicit rejection ends the session; transient server errors keep it.
        if (response.status === 401 || response.status === 403) await clear();
        return null;
      }
      const data = (await response.json()) as AuthResponse;
      await setSession(data);
      return data.accessToken;
    } catch {
      return null;
    } finally {
      refreshing = null;
    }
  })();

  return refreshing;
}

export async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  let response = await rawFetch(path, options, useAuth.getState().accessToken);

  if (response.status === 401 && !options.anonymous && useAuth.getState().refreshToken) {
    const token = await refreshSession();
    if (token) response = await rawFetch(path, options, token);
  }

  if (!response.ok) throw await ApiError.fromResponse(response);
  if (response.status === 204) return undefined as T;
  return (await response.json()) as T;
}
