import { config } from '@/config';
import { request } from './client';
import type {
  AuthResponse,
  BusinessDetail,
  BusinessEngagement,
  BusinessInput,
  BusinessListParams,
  BusinessSummary,
  Category,
  Country,
  PagedResult,
  Rating,
  SocialProvider,
  User,
  MapLinkPreviewResponse,
} from './types';

export const authApi = {
  register: (body: { email: string; password: string; displayName: string; preferredLanguage?: string }) =>
    request<AuthResponse>('/auth/register', { method: 'POST', body, anonymous: true }),

  login: (body: { email: string; password: string }) =>
    request<AuthResponse>('/auth/login', { method: 'POST', body, anonymous: true }),

  social: (body: { provider: SocialProvider; token: string; preferredLanguage?: string }) =>
    request<AuthResponse>('/auth/social', { method: 'POST', body, anonymous: true }),

  logout: (refreshToken: string) =>
    request<void>('/auth/logout', { method: 'POST', body: { refreshToken }, anonymous: true }),
};

export const userApi = {
  me: (screen = 'Profile') => request<User>('/users/me', { screen }),

  update: (body: { displayName: string; avatarUrl?: string | null; preferredLanguage: string; rowVersion: number }) =>
    request<User>('/users/me', { method: 'PUT', body }),
};

export const catalogApi = {
  categories: () => request<Category[]>('/categories', { screen: 'Categories' }),
  countries: () => request<Country[]>('/countries', { screen: 'Countries' }),
};

export type ListKind = 'public' | 'mine' | 'favorites';

const listPath: Record<ListKind, string> = {
  public: '/businesses',
  mine: '/businesses/mine',
  favorites: '/businesses/favorites',
};

export const businessApi = {
  list: (kind: ListKind, params: BusinessListParams, page: number, screen: string) =>
    request<PagedResult<BusinessSummary>>(listPath[kind], {
      screen,
      query: { ...params, page, pageSize: config.pageSize },
    }),

  get: (id: string) => request<BusinessDetail>(`/businesses/${id}`, { screen: 'BusinessDetail' }),

  mapPreview: (url: string) =>
    request<MapLinkPreviewResponse>('/businesses/map-preview', { screen: 'BusinessDetail', query: { url } }),

  create: (body: BusinessInput) => request<BusinessDetail>('/businesses', { method: 'POST', body }),

  update: (id: string, body: BusinessInput & { rowVersion: number }) =>
    request<BusinessDetail>(`/businesses/${id}`, { method: 'PUT', body }),

  remove: (id: string) => request<void>(`/businesses/${id}`, { method: 'DELETE' }),

  like: (id: string, on: boolean) =>
    request<BusinessEngagement>(`/businesses/${id}/like`, { method: on ? 'PUT' : 'DELETE' }),

  favorite: (id: string, on: boolean) =>
    request<BusinessEngagement>(`/businesses/${id}/favorite`, { method: on ? 'PUT' : 'DELETE' }),

  rate: (id: string, body: { rating: number; comment?: string | null }) =>
    request<BusinessEngagement>(`/businesses/${id}/rating`, { method: 'PUT', body }),

  removeRating: (id: string) => request<BusinessEngagement>(`/businesses/${id}/rating`, { method: 'DELETE' }),

  ratings: (id: string, page: number) =>
    request<PagedResult<Rating>>(`/businesses/${id}/ratings`, {
      screen: 'BusinessRatings',
      query: { page, pageSize: config.pageSize },
    }),
};
