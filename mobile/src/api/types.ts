export type UserRole = 'User' | 'Admin';
export type BusinessStatus = 'Pending' | 'Approved' | 'Rejected' | 'Disabled';
export type BusinessSort = 'Newest' | 'TopRated' | 'MostLiked' | 'Name';
export type SocialProvider = 'Google' | 'Facebook';

export type VerificationStatus = 'Unverified' | 'Pending' | 'Verified' | 'Rejected';
export type ClaimStatus = 'Pending' | 'Approved' | 'Rejected';
export type MediaKind = 'Banner' | 'Logo' | 'Gallery' | 'Avatar' | 'IdDocument' | 'ClaimDocument';
export type BusinessReportType = 'FraudScamFake' | 'Duplicate';

export interface User {
  id: string;
  /** Empty string when the user has not given an email address. */
  email: string;
  displayName: string;
  avatarUrl: string | null;
  role: UserRole;
  preferredLanguage: string;
  isActive: boolean;
  rowVersion: number;
  username?: string | null;
  phone?: string | null;
  address?: string | null;
  state?: string | null;
  city?: string | null;
  countryCode?: string | null;
  verificationStatus?: VerificationStatus;
  verificationNote?: string | null;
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
  localName?: string | null;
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
  localName?: string | null;
  categoryId: string;
  categoryNameEn: string;
  categoryNameMy: string;
  description: string | null;
  phone: string | null;
  viberUrl: string | null;
  telegramUrl: string | null;
  whatsAppUrl: string | null;
  lineUrl: string | null;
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
  galleryImageUrls?: string[];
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
  localName?: string | null;
  categoryId: string;
  description?: string | null;
  phone?: string | null;
  viberUrl?: string | null;
  telegramUrl?: string | null;
  whatsAppUrl?: string | null;
  lineUrl?: string | null;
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
  galleryImageUrls?: string[];
}

export interface UploadedMedia {
  /** Stored object name; this is what gets saved on the business / claim / user. */
  objectName: string;
  /** Short-lived URL that can be used to preview the upload. */
  signedUrl: string;
}

export interface Claim {
  id: string;
  businessId: string;
  businessName: string;
  businessLogoImageUrl: string | null;
  userId: string;
  userDisplayName: string;
  userEmail: string;
  status: ClaimStatus;
  notes: string | null;
  legalName?: string | null;
  contactPhone?: string | null;
  contactEmail?: string | null;
  /** Only set by "open a claim": true when the user already had an open claim on the business. */
  alreadyExisted?: boolean;
  documentUrls: string[];
  reviewNote: string | null;
  createdAt: string;
  updatedAt: string;
  reviewedAt: string | null;
  rowVersion: number;
}

export type NotificationType =
  | 'VerificationSubmitted'
  | 'VerificationApproved'
  | 'VerificationRejected'
  | 'BusinessRated'
  | 'BusinessLiked'
  | 'BusinessFavorited'
  | 'ClaimSubmitted'
  | 'ClaimReceived'
  | 'ClaimApproved'
  | 'ClaimRejected'
  | 'BusinessApproved'
  | 'BusinessRejected'
  | 'BusinessDisabled'
  | 'SupportReceived'
  | 'SupportReplied';

export interface AppNotification {
  id: string;
  type: NotificationType;
  title: string;
  message: string;
  /** Free text from the reviewer, e.g. why a request was rejected. */
  reason: string | null;
  isRead: boolean;
  createdAt: string;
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

export interface RatingReportSubmitted {
  id: string;
  status: string;
}

export interface BusinessReportSubmitted {
  id: string;
  createdAt: string;
}

export interface Banner {
  id: string;
  title: string | null;
  imageUrls: string[];
  sortOrder: number;
}
