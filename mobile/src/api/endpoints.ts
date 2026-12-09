import { Platform } from 'react-native';
import { config } from '@/config';
import { request } from './client';
import type {
  AuthResponse,
  Banner,
  BusinessDetail,
  BusinessEngagement,
  BusinessInput,
  BusinessListParams,
  BusinessSummary,
  Category,
  Claim,
  MediaKind,
  AppNotification,
  Country,
  PagedResult,
  Rating,
  RatingReportSubmitted,
  BusinessReportSubmitted,
  BusinessReportType,
  SocialProvider,
  UploadedMedia,
  User,
  MapLinkPreviewResponse,
} from './types';

export interface RegisterBody {
  username: string;
  password: string;
  displayName: string;
  email?: string | null;
  phone?: string | null;
  address?: string | null;
  state?: string | null;
  city?: string | null;
  countryCode?: string | null;
  avatarUrl?: string | null;
  preferredLanguage?: string;
}

export interface ProfileUpdate {
  displayName: string;
  avatarUrl?: string | null;
  email?: string | null;
  phone?: string | null;
  address?: string | null;
  state?: string | null;
  city?: string | null;
  countryCode?: string | null;
  preferredLanguage: string;
  rowVersion: number;
}

export interface VerificationBody {
  idFrontImageUrl: string;
  idBackImageUrl: string;
  phone?: string | null;
  email?: string | null;
}

export interface SupportBody {
  title?: string | null;
  name: string;
  phone?: string | null;
  email?: string | null;
  message: string;
}

export const authApi = {
  register: (body: RegisterBody) => request<AuthResponse>('/auth/register', { method: 'POST', body, anonymous: true }),

  /** `username` may also be an email address (older accounts). */
  login: (body: { username: string; password: string }) =>
    request<AuthResponse>('/auth/login', { method: 'POST', body, anonymous: true }),

  social: (body: { provider: SocialProvider; token: string; preferredLanguage?: string }) =>
    request<AuthResponse>('/auth/social', { method: 'POST', body, anonymous: true }),

  logout: (refreshToken: string) =>
    request<void>('/auth/logout', { method: 'POST', body: { refreshToken }, anonymous: true }),
};

export const userApi = {
  me: (screen = 'Profile') => request<User>('/users/me', { screen }),

  update: (body: ProfileUpdate) => request<User>('/users/me', { method: 'PUT', body }),

  submitVerification: (body: VerificationBody) => request<User>('/users/me/verification', { method: 'POST', body }),
};

/** A file chosen with the image / document picker, ready to be uploaded. */
export interface PickedFile {
  uri: string;
  name: string;
  mimeType: string;
  /** Web only: the browser File object. */
  file?: Blob;
  size?: number;
}

export const mediaApi = {
  async upload(kind: MediaKind, picked: PickedFile): Promise<UploadedMedia> {
    const form = new FormData();
    form.append('kind', kind);
    if (Platform.OS === 'web') {
      const blob = picked.file ?? (await (await fetch(picked.uri)).blob());
      form.append('file', blob, picked.name);
    } else {
      // React Native turns this { uri, name, type } object into a file part.
      form.append('file', { uri: picked.uri, name: picked.name, type: picked.mimeType } as unknown as Blob);
    }
    return request<UploadedMedia>('/media', { method: 'POST', body: form, timeoutMs: 120_000 });
  },
};

export const notificationApi = {
  list: (page: number) =>
    request<PagedResult<AppNotification>>('/notifications', { screen: 'Notifications', query: { page, pageSize: config.pageSize } }),

  get: (id: string) => request<AppNotification>(`/notifications/${id}`, { screen: 'NotificationDetail' }),

  unreadCount: () => request<{ count: number }>('/notifications/unread-count'),

  markRead: (id: string) => request<AppNotification>(`/notifications/${id}/read`, { method: 'POST' }),

  markAllRead: () => request<void>('/notifications/read-all', { method: 'POST' }),
};

export const claimApi = {
  create: (businessId: string) => request<Claim>(`/businesses/${businessId}/claims`, { method: 'POST' }),

  list: (page: number) =>
    request<PagedResult<Claim>>('/claims', { screen: 'MyClaims', query: { page, pageSize: config.pageSize } }),

  get: (id: string) => request<Claim>(`/claims/${id}`, { screen: 'ClaimDetail' }),

  update: (
    id: string,
    body: {
      notes: string | null;
      legalName: string | null;
      contactPhone: string | null;
      contactEmail: string | null;
      documentUrls: string[];
      rowVersion: number;
    },
  ) => request<Claim>(`/claims/${id}`, { method: 'PUT', body }),
};

/** Contact-form message to the support team. The reply arrives later as an in-app notification. */
export const supportApi = {
  submit: (body: SupportBody) => request<{ id: string; createdAt: string }>('/support/messages', { method: 'POST', body }),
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

  reportRating: (ratingId: string, reason?: string) =>
    request<RatingReportSubmitted>(`/businesses/ratings/${ratingId}/report`, {
      method: 'POST',
      body: { reason: reason ?? null },
    }),

  reportBusiness: (id: string, body: { reportType: BusinessReportType; name: string | null; email: string | null; phone: string | null; message: string | null }) =>
    request<BusinessReportSubmitted>(`/businesses/${id}/report`, { method: 'POST', body }),
};

export const bannerApi = {
  list: () => request<Banner[]>('/banners', { screen: 'Home' }),
};
