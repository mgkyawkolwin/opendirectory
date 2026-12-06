import type { Ionicons } from '@expo/vector-icons';
import type { ClaimStatus, NotificationType, VerificationStatus } from '@/api/types';

type Tone = 'success' | 'warning' | 'danger' | 'neutral';

type NotificationTone = 'success' | 'danger' | 'primary';

const notificationVisuals: Record<NotificationType, { name: keyof typeof Ionicons.glyphMap; tone: NotificationTone }> = {
  VerificationSubmitted: { name: 'shield-half', tone: 'primary' },
  VerificationApproved: { name: 'shield-checkmark', tone: 'success' },
  VerificationRejected: { name: 'close-circle', tone: 'danger' },
  BusinessRated: { name: 'star', tone: 'primary' },
  BusinessLiked: { name: 'thumbs-up', tone: 'primary' },
  BusinessFavorited: { name: 'heart', tone: 'primary' },
  ClaimSubmitted: { name: 'document-text', tone: 'primary' },
  ClaimReceived: { name: 'ribbon', tone: 'primary' },
  ClaimApproved: { name: 'checkmark-circle', tone: 'success' },
  ClaimRejected: { name: 'close-circle', tone: 'danger' },
  BusinessApproved: { name: 'storefront', tone: 'success' },
  BusinessRejected: { name: 'close-circle', tone: 'danger' },
  BusinessDisabled: { name: 'ban', tone: 'danger' },
  SupportReceived: { name: 'headset', tone: 'primary' },
  SupportReplied: { name: 'chatbubble-ellipses', tone: 'primary' },
};

export const notificationIcon = (type: NotificationType): { name: keyof typeof Ionicons.glyphMap; tone: NotificationTone } =>
  notificationVisuals[type] ?? { name: 'notifications', tone: 'primary' };

/** Types whose reason / note is a rejection reason rather than a comment. */
export const isRejection = (type: NotificationType): boolean =>
  type === 'VerificationRejected' || type === 'ClaimRejected' || type === 'BusinessRejected' || type === 'BusinessDisabled';

export const claimTone: Record<ClaimStatus, Tone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
};

export const verificationTone: Record<VerificationStatus, Tone> = {
  Unverified: 'neutral',
  Pending: 'warning',
  Verified: 'success',
  Rejected: 'danger',
};
