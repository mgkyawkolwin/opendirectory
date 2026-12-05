export type UserRole = 'User' | 'Admin';
export type BusinessStatus = 'Pending' | 'Approved' | 'Rejected' | 'Disabled';
export type BusinessSort = 'Newest' | 'TopRated' | 'MostLiked' | 'Name';
export type SocialProvider = 'Google' | 'Facebook';

export interface User {
  id: string;
  email: string;
  displayName: string;
  avatarUrl: string | null;
  role: UserRole;
  preferredLanguage: string;
  isActive: boolean;
  rowVersion: number;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAt: string;
  user: User;
}

export interface Category {
  id: string;
  nameEn: string;
  nameMy: string;
  icon: string | null;
}

export interface Country {
  id: string;
  code: string;
  nameEn: string;
  nameMy: string;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  hasMore: boolean;
}

export interface BusinessSummary {
  id: string;
  name: string;
  categoryId: string;
  categoryNameEn: string;
  categoryNameMy: string;
  city: string | null;
  countryCode: string;
  bannerImageUrl: string | null;
  logoImageUrl: string | null;
  ratingAvg: number;
  ratingCount: number;
  likeCount: number;
  status: BusinessStatus;
  isLiked: boolean;
  isFavorite: boolean;
}

export interface BusinessDetail {
  id: string;
  ownerUserId: string;
  name: string;
  categoryId: string;
  categoryNameEn: string;
  categoryNameMy: string;
  description: string | null;
  phone: string | null;
  email: string | null;
  website: string | null;
  facebookUrl: string | null;
  instagramUrl: string | null;
  tiktokUrl: string | null;
  youtubeUrl: string | null;
  address: string | null;
  city: string | null;
  state: string | null;
  countryCode: string;
  mapLocationUrl: string | null;
  bannerImageUrl: string | null;
  logoImageUrl: string | null;
  status: BusinessStatus;
  likeCount: number;
  favoriteCount: number;
  ratingCount: number;
  ratingAvg: number;
  isLiked: boolean;
  isFavorite: boolean;
  myRating: number | null;
  myComment: string | null;
  createdAt: string;
  rowVersion: number;
}

export interface BusinessEngagement {
  likeCount: number;
  favoriteCount: number;
  ratingCount: number;
  ratingAvg: number;
  isLiked: boolean;
  isFavorite: boolean;
  myRating: number | null;
  myComment: string | null;
}

export interface Rating {
  id: string;
  userId: string;
  userDisplayName: string;
  userAvatarUrl: string | null;
  rating: number;
  comment: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface BusinessInput {
  name: string;
  categoryId: string;
  description?: string | null;
  phone?: string | null;
  email?: string | null;
  website?: string | null;
  facebookUrl?: string | null;
  instagramUrl?: string | null;
  tiktokUrl?: string | null;
  youtubeUrl?: string | null;
  address?: string | null;
  city?: string | null;
  state?: string | null;
  countryCode: string;
  mapLocationUrl?: string | null;
  bannerImageUrl?: string | null;
  logoImageUrl?: string | null;
}

export interface MapLinkPreviewResponse {
  imageUrl: string | null;
}

export interface BusinessListParams {
  search?: string;
  categoryId?: string;
  countryCode?: string;
  city?: string;
  minRating?: number;
  sort?: BusinessSort;
}
