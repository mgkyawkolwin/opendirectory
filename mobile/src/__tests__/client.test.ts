import { buildUrl, request } from '@/api/client';
import { ApiError } from '@/api/errors';
import { useAuth } from '@/store/auth';
import { usePreferences } from '@/store/preferences';
import type { AuthResponse } from '@/api/types';

const user = {
  id: 'u1', email: 'a@b.com', displayName: 'A', avatarUrl: null, role: 'User' as const,
  preferredLanguage: 'en', isActive: true, rowVersion: 1,
};

const session = (access: string, refresh: string): AuthResponse => ({
  accessToken: access, refreshToken: refresh, accessTokenExpiresAt: '2030-01-01T00:00:00Z', user,
});

const json = (status: number, body?: unknown) =>
  ({
    ok: status >= 200 && status < 300,
    status,
    statusText: '',
    json: async () => body,
  }) as Response;

const fetchMock = jest.fn();
beforeEach(async () => {
  fetchMock.mockReset();
  (globalThis as { fetch: unknown }).fetch = fetchMock;
  await useAuth.getState().clear();
  usePreferences.setState({ language: 'en' });
});

describe('buildUrl', () => {
  it('encodes and skips empty query values', () => {
    const url = buildUrl('/businesses', { search: 'a b&c', page: 2, categoryId: '', city: undefined, minRating: 0 });
    expect(url).toMatch(/\/businesses\?search=a%20b%26c&page=2&minRating=0$/);
  });

  it('returns the bare url without a query', () => {
    expect(buildUrl('/categories')).toMatch(/\/categories$/);
  });
});

describe('request', () => {
  it('sends page-activity and localization headers', async () => {
    usePreferences.setState({ language: 'my' });
    fetchMock.mockResolvedValue(json(200, { ok: true }));

    await request('/businesses', { screen: 'Explore' });

    const [, init] = fetchMock.mock.calls[0];
    expect(init.headers['X-Screen-Name']).toBe('Explore');
    expect(init.headers['Accept-Language']).toBe('my');
    expect(init.headers['X-Device-Id']).toBeTruthy();
    expect(init.headers['X-Platform']).toBeTruthy();
    expect(init.headers.Authorization).toBeUndefined();
  });

  it('adds the bearer token when signed in and omits it for anonymous calls', async () => {
    await useAuth.getState().setSession(session('access-1', 'refresh-1'));
    fetchMock.mockResolvedValue(json(200, {}));

    await request('/users/me');
    await request('/auth/login', { method: 'POST', body: {}, anonymous: true });

    expect(fetchMock.mock.calls[0][1].headers.Authorization).toBe('Bearer access-1');
    expect(fetchMock.mock.calls[1][1].headers.Authorization).toBeUndefined();
  });

  it('refreshes the session once on 401 and retries with the new token', async () => {
    await useAuth.getState().setSession(session('expired', 'refresh-1'));
    fetchMock
      .mockResolvedValueOnce(json(401))
      .mockResolvedValueOnce(json(200, session('fresh', 'refresh-2')))
      .mockResolvedValueOnce(json(200, { id: 'x' }));

    const result = await request<{ id: string }>('/users/me');

    expect(result.id).toBe('x');
    expect(fetchMock).toHaveBeenCalledTimes(3);
    expect(fetchMock.mock.calls[1][0]).toMatch(/\/auth\/refresh$/);
    expect(fetchMock.mock.calls[2][1].headers.Authorization).toBe('Bearer fresh');
    expect(useAuth.getState().refreshToken).toBe('refresh-2');
  });

  it('signs the user out when the refresh token is rejected', async () => {
    await useAuth.getState().setSession(session('expired', 'revoked'));
    fetchMock.mockResolvedValueOnce(json(401)).mockResolvedValueOnce(json(401, { code: 'INVALID_REFRESH_TOKEN' }));

    await expect(request('/users/me')).rejects.toBeInstanceOf(ApiError);
    expect(useAuth.getState().user).toBeNull();
  });

  it('maps problem+json errors to ApiError with code and field errors', async () => {
    fetchMock.mockResolvedValue(
      json(400, { code: 'VALIDATION_FAILED', title: 'Validation failed', errors: { email: ['bad email'] } }),
    );

    const error = (await request('/auth/register', { method: 'POST', body: {}, anonymous: true }).catch((e) => e)) as ApiError;

    expect(error).toBeInstanceOf(ApiError);
    expect(error.code).toBe('VALIDATION_FAILED');
    expect(error.status).toBe(400);
    expect(error.fieldErrors.email).toEqual(['bad email']);
  });

  it('flags 409 as a conflict', async () => {
    fetchMock.mockResolvedValue(json(409, { code: 'CONCURRENCY_CONFLICT', title: 'conflict' }));
    const error = (await request('/x', { method: 'PUT', body: {} }).catch((e) => e)) as ApiError;
    expect(error.isConflict).toBe(true);
  });

  it('turns network failures into NETWORK_ERROR', async () => {
    fetchMock.mockRejectedValue(new Error('offline'));
    const error = (await request('/x').catch((e) => e)) as ApiError;
    expect(error.code).toBe('NETWORK_ERROR');
    expect(error.status).toBe(0);
  });

  it('returns undefined for 204 responses', async () => {
    fetchMock.mockResolvedValue({ ok: true, status: 204, json: async () => undefined } as Response);
    await expect(request('/businesses/1', { method: 'DELETE' })).resolves.toBeUndefined();
  });
});
