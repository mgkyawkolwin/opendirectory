import React from 'react';
import { Image, Pressable, StyleSheet, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useTranslation } from 'react-i18next';
import { radius, spacing, useTheme } from '@/theme';
import { localizedName } from '@/i18n';
import { usePreferences } from '@/store/preferences';
import type { BusinessSummary } from '@/api/types';
import { AppText } from './AppText';
import { Badge } from './Chips';
import { RatingStars } from './RatingStars';

interface Props {
  business: BusinessSummary;
  onPress: () => void;
  showStatus?: boolean;
}

export function BusinessCard({ business, onPress, showStatus }: Props) {
  const { colors } = useTheme();
  const { t } = useTranslation();
  const language = usePreferences((s) => s.language);

  const category = localizedName({ nameEn: business.categoryNameEn, nameMy: business.categoryNameMy }, language);
  const location = [business.city, business.countryCode].filter(Boolean).join(', ');
  const statusTone = business.status === 'Approved' ? 'success' : business.status === 'Pending' ? 'warning' : 'danger';
  const imageUri = business.logoImageUrl ?? business.bannerImageUrl;

  return (
    <Pressable
      testID={`business-${business.id}`}
      accessibilityRole="button"
      onPress={onPress}
      style={({ pressed }) => [
        styles.card,
        { backgroundColor: colors.surface, borderColor: colors.border, opacity: pressed ? 0.9 : 1 },
      ]}
    >
      {imageUri ? (
        <Image source={{ uri: imageUri }} style={styles.image} accessibilityIgnoresInvertColors />
      ) : (
        <View style={[styles.image, styles.placeholder, { backgroundColor: colors.primarySoft }]}>
          <Ionicons name="storefront-outline" size={30} color={colors.primary} />
        </View>
      )}

      <View style={styles.body}>
        <View style={styles.titleRow}>
          <AppText variant="heading" numberOfLines={1} style={styles.flex}>
            {business.name}
          </AppText>
          {business.isFavorite ? <Ionicons name="heart" size={18} color={colors.danger} testID="favorite-indicator" /> : null}
        </View>
        {business.localName ? (
          <AppText variant="caption" tone="secondary" numberOfLines={1} testID="business-local-name">
            {business.localName}
          </AppText>
        ) : null}
        <AppText variant="label" tone="primary" numberOfLines={1}>
          {category}
        </AppText>
        {location ? (
          <View style={styles.row}>
            <Ionicons name="location-outline" size={14} color={colors.textSecondary} />
            <AppText variant="caption" tone="secondary" numberOfLines={1}>
              {location}
            </AppText>
          </View>
        ) : null}
        <View style={styles.row}>
          <RatingStars value={business.ratingAvg} size={13} />
          <AppText variant="caption" tone="secondary">
            {business.ratingCount > 0 ? `${business.ratingAvg.toFixed(1)} · ${t('business.ratingsCount', { count: business.ratingCount })}` : t('business.noRatingsYet')}
          </AppText>
        </View>
        <View style={styles.row}>
          <Ionicons name={business.isLiked ? 'thumbs-up' : 'thumbs-up-outline'} size={14} color={business.isLiked ? colors.primary : colors.textSecondary} />
          <AppText variant="caption" tone="secondary">
            {t('business.likesCount', { count: business.likeCount })}
          </AppText>
          {showStatus ? <Badge label={t(`status.${business.status}`)} tone={statusTone} /> : null}
        </View>
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  card: {
    flexDirection: 'row',
    gap: spacing.md,
    padding: spacing.md,
    marginBottom: spacing.md,
    borderRadius: radius.lg,
    borderWidth: StyleSheet.hairlineWidth,
  },
  image: { width: 88, height: 88, borderRadius: radius.md },
  placeholder: { alignItems: 'center', justifyContent: 'center' },
  body: { flex: 1, gap: 2, justifyContent: 'center' },
  titleRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  flex: { flex: 1 },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, flexWrap: 'wrap' },
});
