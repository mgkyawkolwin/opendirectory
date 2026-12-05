import type { Ionicons } from '@expo/vector-icons';
import type { ClaimStatus, NotificationType, VerificationStatus } from '@/api/types';

type Tone = 'success' | 'warning' | 'danger' | 'neutral';

export const notificationIcon = (type: NotificationType): { name: keyof typeof Ionicons.glyphMap; tone: 'success' | 'danger' } =>
  type === 'VerificationApproved' ? { name: 'shield-checkmark', tone: 'success' } : { name: 'close-circle', tone: 'danger' };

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
