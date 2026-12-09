import React, { useEffect, useState } from 'react';
import { Image, Linking, StyleSheet, View } from 'react-native';
import Head from 'expo-router/head';
import { router, Stack, useLocalSearchParams } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useTranslation } from 'react-i18next';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { Avatar, Badge } from '@/components/Chips';
import { ImageGallery } from '@/components/ImageGallery';
import { Card, Screen } from '@/components/Layout';
import { PagedList } from '@/components/PagedList';
import { RatingStars } from '@/components/RatingStars';
import { ErrorState, Loading } from '@/components/StateViews';
import { TextField } from '@/components/TextField';
import { ApiError } from '@/api/errors';
import { businessApi } from '@/api/endpoints';
import type { BusinessDetail, Rating } from '@/api/types';
import { promptLogin, useRequireAuth } from '@/hooks/useHelpers';
import { useBusiness, useRateBusiness, useRatings, useToggleFavorite, useToggleLike } from '@/hooks/useBusinesses';
import { useCreateClaim } from '@/hooks/useClaims';
import { localizedName } from '@/i18n';
import { useAuth } from '@/store/auth';
import { usePreferences } from '@/store/preferences';
import { radius, spacing, useTheme } from '@/theme';
import { errorMessage } from '@/utils/errors';
import { businessShareUrl, businessSummary, shareBusiness } from '@/utils/share';
import { toast } from '@/utils/toast';

const open = (url: string) => void Linking.openURL(url).catch(() => undefined);

function mapUrl(b: BusinessDetail): string {
  if (b.mapLocationUrl) return b.mapLocationUrl;

  const query = [b.name, b.address, b.city, b.countryCode].filter(Boolean).join(' ');
  return `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(query)}`;
}

const MAP_LABEL_MAX_LENGTH = 40;

/** Shortens long links for display only; the full URL is still used when opening. */
function shortenUrl(url: string, max = MAP_LABEL_MAX_LENGTH): string {
  return url.length > max ? `${url.slice(0, max)}…` : url;
}

function InfoRow({ icon, label, value, onPress }: { icon: keyof typeof Ionicons.glyphMap; label: string; value: string; onPress?: () => void }) {
  const { colors } = useTheme();
  return (
    <View style={styles.infoRow} accessibilityLabel={label}>
      <Ionicons name={icon} size={18} color={colors.textSecondary} />
      <AppText style={styles.flex} tone={onPress ? 'primary' : 'text'} onPress={onPress}>
        {value}
      </AppText>
    </View>
  );
}

function RatingForm({ business }: { business: BusinessDetail }) {
  const { t } = useTranslation();
  const rate = useRateBusiness(business.id);
  const [value, setValue] = useState(business.myRating ?? 0);
  const [comment, setComment] = useState(business.myComment ?? '');
  const [error, setError] = useState<string>();

  const save = () => {
    if (value < 1) {
      setError(t('business.pickRating'));
      return;
    }
    setError(undefined);
    rate.mutate({ rating: value, comment: comment.trim() || null }, {
      onSuccess: () => toast.success(t('business.ratingSaved')),
      onError: (e) => setError(errorMessage(e)),
    });
  };

  const remove = () =>
    rate.mutate(null, { onError: (e) => setError(errorMessage(e)) });

  return (
    <Card style={styles.section}>
      <AppText variant="heading">{t('business.rateTitle')}</AppText>
      <RatingStars value={value} onChange={setValue} size={32} />
      <TextField
        testID="rating-comment"
        label={t('business.commentLabel')}
        placeholder={t('business.commentPlaceholder')}
        value={comment}
        onChangeText={setComment}
        multiline
        maxLength={2000}
      />
      {error ? (
        <AppText tone="danger" testID="rating-error">
          {error}
        </AppText>
      ) : null}
      <Button
        testID="rating-submit"
        title={business.myRating ? t('business.updateRating') : t('business.submitRating')}
        onPress={save}
        loading={rate.isPending}
      />
      {business.myRating ? <Button title={t('business.removeRating')} variant="ghost" onPress={remove} disabled={rate.isPending} /> : null}
    </Card>
  );
}

function DetailHeader({ business }: { business: BusinessDetail }) {
  const { t } = useTranslation();
  const { colors } = useTheme();
  const language = usePreferences((s) => s.language);
  const user = useAuth((s) => s.user);
  const requireAuth = useRequireAuth();
  const like = useToggleLike(business.id);
  const favorite = useToggleFavorite(business.id);
  const createClaim = useCreateClaim();

  const isOwner = user?.id === business.ownerUserId;
  const canRate = !isOwner && business.status === 'Approved';
  const canClaim = canRate;
  const category = localizedName({ nameEn: business.categoryNameEn, nameMy: business.categoryNameMy }, language);
  const socialLinks = [
    { label: 'Facebook', icon: 'logo-facebook' as const, url: business.facebookUrl },
    { label: 'Instagram', icon: 'logo-instagram' as const, url: business.instagramUrl },
    { label: 'TikTok', icon: 'logo-tiktok' as const, url: business.tiktokUrl },
    { label: 'YouTube', icon: 'logo-youtube' as const, url: business.youtubeUrl },
  ].flatMap((s) => (s.url ? [{ label: s.label, icon: s.icon, url: s.url }] : []));
  const location = [business.address, business.city, business.state, business.countryCode].filter(Boolean).join(', ');
  const statusTone = business.status === 'Approved' ? 'success' : business.status === 'Pending' ? 'warning' : 'danger';
  const mapUrlValue = mapUrl(business);

  const claim = () => {
    if (!requireAuth(t('claims.loginRequired'))) return;
    createClaim.mutate(business.id, {
      onSuccess: (c) => {
        const open = () => router.push({ pathname: '/claim/[id]', params: { id: c.id } });
        // An open claim already exists: tell the user instead of silently reopening it.
        if (c.alreadyExisted) {
          toast.info(t('claims.alreadySubmittedMessage'), {
            title: t('claims.alreadySubmittedTitle'),
            action: { label: t('claims.viewClaim'), onPress: open },
          });
          return;
        }
        open();
      },
      onError: (e) => {
        // A session that is no longer valid reads as "not signed in", not as a missing claim.
        if (e instanceof ApiError && e.status === 401) promptLogin(t, t('claims.loginRequired'));
        else toast.error(errorMessage(e));
      },
    });
  };
  const [mapImageUrl, setMapImageUrl] = useState<string | null>(null);

  useEffect(() => {
    // Without a map link there is nothing to load (and the preview below is not rendered).
    if (!business.mapLocationUrl) return;

    let active = true;
    void businessApi.mapPreview(business.mapLocationUrl)
      .then((r) => {
        if (active) setMapImageUrl(r.imageUrl);
      })
      .catch(() => {
        if (active) setMapImageUrl(null);
      });

    return () => {
      active = false;
    };
  }, [business.mapLocationUrl]);

  return (
    <View style={styles.header}>
      {business.bannerImageUrl ? (
        <Image source={{ uri: business.bannerImageUrl }} style={styles.hero} accessibilityIgnoresInvertColors />
      ) : (
        <View style={[styles.hero, styles.heroPlaceholder, { backgroundColor: colors.primarySoft }]}>
          <Ionicons name="storefront-outline" size={56} color={colors.primary} />
        </View>
      )}

      {business.logoImageUrl ? (
        <View style={[styles.logoWrap, { backgroundColor: colors.surface, borderColor: colors.border }]}> 
          <Image source={{ uri: business.logoImageUrl }} style={styles.logo} accessibilityIgnoresInvertColors />
        </View>
      ) : null}

      <View style={styles.titleBlock}>
        <AppText variant="title" testID="business-name">
          {business.name}
        </AppText>
        {business.localName ? (
          <AppText variant="heading" tone="secondary" testID="business-local-name">
            {business.localName}
          </AppText>
        ) : null}
        <AppText tone="primary" variant="label">
          {category}
        </AppText>
        {location ? (
          <AppText tone="secondary" variant="label">
            {location}
          </AppText>
        ) : null}
        <View style={styles.ratingRow}>
          <RatingStars value={business.ratingAvg} size={18} />
          <AppText tone="secondary" variant="label">
            {business.ratingCount > 0
              ? `${business.ratingAvg.toFixed(1)} · ${t('business.ratingsCount', { count: business.ratingCount })}`
              : t('business.noRatingsYet')}
          </AppText>
        </View>
        {business.status !== 'Approved' ? <Badge label={t(`status.${business.status}`)} tone={statusTone} /> : null}
        {isOwner ? (
          <AppText tone="secondary" variant="caption">
            {business.status !== 'Approved' ? t('business.statusNotice') : t('business.ownerNotice')}
          </AppText>
        ) : null}
      </View>

      <View style={styles.actions}>
        <Button
          testID="like-button"
          style={styles.action}
          variant={business.isLiked ? 'primary' : 'outline'}
          icon={business.isLiked ? 'thumbs-up' : 'thumbs-up-outline'}
          title={`${business.isLiked ? t('business.liked') : t('business.like')} · ${business.likeCount}`}
          loading={like.isPending}
          onPress={() => requireAuth() && like.mutate(!business.isLiked)}
        />
        <Button
          testID="favorite-button"
          style={styles.action}
          variant={business.isFavorite ? 'primary' : 'outline'}
          icon={business.isFavorite ? 'heart' : 'heart-outline'}
          title={business.isFavorite ? t('business.favorited') : t('business.favorite')}
          loading={favorite.isPending}
          onPress={() => requireAuth() && favorite.mutate(!business.isFavorite)}
        />
        <Button
          testID="share-button"
          style={styles.action}
          variant="outline"
          icon="share-social-outline"
          title={t('business.share')}
          onPress={() =>
            void shareBusiness({
              id: business.id,
              name: business.name,
              copiedMessage: t('business.shareCopied'),
              failedMessage: t('business.shareFailed'),
            })
          }
        />
      </View>
      {business.phone || business.website ? (
        <View style={styles.actions}>
          {business.phone ? <Button style={styles.action} variant="secondary" icon="call-outline" title={t('business.call')} onPress={() => open(`tel:${business.phone}`)} /> : null}
          {business.website ? <Button style={styles.action} variant="secondary" icon="globe-outline" title={t('business.openWebsite')} onPress={() => open(business.website as string)} /> : null}
        </View>
      ) : null}
      {isOwner ? (
        <Button
          testID="edit-business"
          variant="outline"
          icon="create-outline"
          title={t('common.edit')}
          onPress={() => router.push({ pathname: '/business/form', params: { id: business.id } })}
        />
      ) : null}

      {canClaim ? (
        <Button
          testID="claim-business"
          variant="outline"
          icon="ribbon-outline"
          title={t('claims.claimButton')}
          loading={createClaim.isPending}
          onPress={claim}
        />
      ) : null}

      {business.status === 'Approved' ? (
        <Button
          testID="report-business"
          variant="danger"
          icon="warning-outline"
          title={t('businessReport.button')}
          onPress={() => {
            if (!requireAuth(t('businessReport.signInRequired'))) return;
            router.push({ pathname: '/business/report/[id]', params: { id: business.id } });
          }}
        />
      ) : null}

      {business.description ? (
        <Card style={styles.section}>
          <AppText variant="heading">{t('business.about')}</AppText>
          <AppText>{business.description}</AppText>
        </Card>
      ) : null}

      {business.galleryImageUrls && business.galleryImageUrls.length > 0 ? (
        <Card style={styles.section}>
          <AppText variant="heading">{t('business.gallery')}</AppText>
          <ImageGallery images={business.galleryImageUrls} />
        </Card>
      ) : null}

      {business.phone || business.viberUrl || business.telegramUrl || business.whatsAppUrl || business.lineUrl || business.email || business.website || location || business.mapLocationUrl ? (
        <Card style={styles.section}>
          <AppText variant="heading">{t('business.contact')}</AppText>
          {business.phone ? <InfoRow icon="call-outline" label={t('business.phone')} value={business.phone} onPress={() => open(`tel:${business.phone}`)} /> : null}
          {business.viberUrl ? <InfoRow icon="chatbubble-ellipses-outline" label="Viber" value={shortenUrl(business.viberUrl)} onPress={() => open(business.viberUrl as string)} /> : null}
          {business.telegramUrl ? <InfoRow icon="paper-plane-outline" label="Telegram" value={shortenUrl(business.telegramUrl)} onPress={() => open(business.telegramUrl as string)} /> : null}
          {business.whatsAppUrl ? <InfoRow icon="logo-whatsapp" label="WhatsApp" value={shortenUrl(business.whatsAppUrl)} onPress={() => open(business.whatsAppUrl as string)} /> : null}
          {business.lineUrl ? <InfoRow icon="chatbubbles-outline" label="LINE" value={shortenUrl(business.lineUrl)} onPress={() => open(business.lineUrl as string)} /> : null}
          {business.email ? <InfoRow icon="mail-outline" label={t('business.email')} value={business.email} onPress={() => open(`mailto:${business.email}`)} /> : null}
          {business.website ? <InfoRow icon="globe-outline" label={t('business.website')} value={business.website} onPress={() => open(business.website as string)} /> : null}
          {location ? <InfoRow icon="location-outline" label={t('business.address')} value={location} /> : null}
          {business.mapLocationUrl ? (
            <>
              {mapImageUrl ? <Image testID="map-preview" source={{ uri: mapImageUrl }} style={styles.mapPreview} resizeMode="cover" accessibilityIgnoresInvertColors /> : null}
            </>
          ) : null}
          {business.mapLocationUrl || location ? (
            <Button testID="open-map" style={styles.action} variant="secondary" icon="map-outline" title={t('business.openMap')} onPress={() => open(mapUrlValue)} />
          ) : null}
        </Card>
      ) : null}

      {socialLinks.length > 0 ? (
        <Card style={styles.section}>
          <AppText variant="heading">{t('business.social')}</AppText>
          {socialLinks.map((s) => (
            <InfoRow key={s.label} icon={s.icon} label={s.label} value={s.label} onPress={() => open(s.url)} />
          ))}
        </Card>
      ) : null}

      {canRate ? (
        user ? (
          <RatingForm key={`${business.myRating ?? 0}:${business.myComment ?? ''}`} business={business} />
        ) : (
          <Button testID="signin-to-rate" title={t('business.rateTitle')} icon="star-outline" variant="secondary" onPress={() => requireAuth()} />
        )
      ) : null}

      <AppText variant="heading" style={styles.reviews}>
        {t('business.reviews')}
      </AppText>
    </View>
  );
}

function ReviewItem({ review }: { review: Rating }) {
  const { t } = useTranslation();
  const { colors } = useTheme();
  const requireAuth = useRequireAuth();
  const [reported, setReported] = useState(false);
  const [reporting, setReporting] = useState(false);

  const report = () => {
    if (!requireAuth(t('business.reportSignIn'))) return;
    if (reported || reporting) return;
    setReporting(true);
    void businessApi.reportRating(review.id)
      .then(() => {
        setReported(true);
        toast.success(t('business.reportSubmitted'));
      })
      .catch((e) => toast.error(errorMessage(e)))
      .finally(() => setReporting(false));
  };

  return (
    <View style={[styles.review, { borderColor: colors.border, backgroundColor: colors.surface }]}>
      <Avatar name={review.userDisplayName} uri={review.userAvatarUrl} size={36} />
      <View style={styles.flex}>
        <AppText variant="label">{review.userDisplayName}</AppText>
        <RatingStars value={review.rating} size={13} />
        {review.comment ? <AppText>{review.comment}</AppText> : null}
        <AppText variant="caption" tone="secondary">
          {new Date(review.updatedAt).toLocaleDateString()}
        </AppText>
        <Button
          testID={`report-review-${review.id}`}
          title={reported ? t('business.reported') : t('business.report')}
          icon="flag-outline"
          variant="ghost"
          loading={reporting}
          disabled={reported}
          onPress={report}
        />
      </View>
    </View>
  );
}

export default function BusinessDetailScreen() {
  const { t } = useTranslation();
  const { id } = useLocalSearchParams<{ id: string }>();
  const detail = useBusiness(id);
  const ratings = useRatings(id);

  if (detail.isLoading) {
    return (
      <Screen>
        <Loading />
      </Screen>
    );
  }

  if (detail.isError || !detail.data) {
    const notFound = detail.error instanceof ApiError && detail.error.status === 404;
    return (
      <Screen>
        <ErrorState message={notFound ? t('business.notFound') : errorMessage(detail.error)} onRetry={notFound ? undefined : () => void detail.refetch()} />
      </Screen>
    );
  }

  const business = detail.data;
  const summary = businessSummary(business.description, [business.categoryNameEn, business.city].filter(Boolean).join(' · '));
  const query = {
    ...ratings,
    refetch: async () => {
      await Promise.all([detail.refetch(), ratings.refetch()]);
    },
  };

  return (
    <Screen>
      <Head>
        <title>{`${business.name} | Open Directory`}</title>
        <meta name="description" content={summary} />
        <meta property="og:site_name" content="Open Directory" />
        <meta property="og:type" content="website" />
        <meta property="og:title" content={business.name} />
        <meta property="og:description" content={summary} />
        <meta property="og:url" content={businessShareUrl(business.id)} />
        {business.bannerImageUrl || business.logoImageUrl ? <meta property="og:image" content={business.bannerImageUrl ?? business.logoImageUrl ?? undefined} /> : null}
      </Head>
      <Stack.Screen options={{ title: business.name }} />
      <PagedList
        testID="reviews-list"
        data={ratings.items}
        query={query}
        keyExtractor={(r) => r.id}
        header={<DetailHeader business={business} />}
        emptyIcon="chatbubble-ellipses-outline"
        emptyTitle={t('business.noReviews')}
        emptyMessage={t('business.noReviewsHint')}
        renderItem={({ item }) => <ReviewItem review={item} />}
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  header: { gap: spacing.md, marginBottom: spacing.md },
  hero: { height: 200, borderRadius: radius.lg, width: '100%' },
  heroPlaceholder: { alignItems: 'center', justifyContent: 'center' },
  logoWrap: {
    alignSelf: 'flex-start',
    marginTop: -38,
    marginLeft: spacing.md,
    borderRadius: radius.lg,
    padding: spacing.xs,
    borderWidth: StyleSheet.hairlineWidth,
  },
  logo: { width: 72, height: 72, borderRadius: radius.md },
  titleBlock: { gap: 4 },
  ratingRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  actions: { flexDirection: 'row', gap: spacing.sm },
  action: { flex: 1, paddingHorizontal: spacing.sm },
  section: { gap: spacing.md },
  mapPreview: { width: '100%', height: 170, borderRadius: radius.md },
  infoRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  flex: { flex: 1 },
  reviews: { marginTop: spacing.sm },
  review: {
    flexDirection: 'row',
    gap: spacing.md,
    padding: spacing.md,
    marginBottom: spacing.md,
    borderRadius: radius.md,
    borderWidth: StyleSheet.hairlineWidth,
  },
  reportButton: { marginLeft: 'auto' },
});
