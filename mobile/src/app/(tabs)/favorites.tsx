import React from 'react';
import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { BusinessCard } from '@/components/BusinessCard';
import { Screen } from '@/components/Layout';
import { PagedList } from '@/components/PagedList';
import { EmptyState } from '@/components/StateViews';
import { useBusinessList } from '@/hooks/useBusinesses';
import { useAuth } from '@/store/auth';

export default function FavoritesScreen() {
  const { t } = useTranslation();
  const signedIn = useAuth((s) => s.user !== null);
  const list = useBusinessList('favorites', {}, 'Favorites', signedIn);

  if (!signedIn) {
    return (
      <Screen>
        <EmptyState
          icon="heart-outline"
          title={t('auth.loginRequiredTitle')}
          message={t('auth.loginRequiredMessage')}
          actionLabel={t('auth.signIn')}
          onAction={() => router.push('/login')}
        />
      </Screen>
    );
  }

  return (
    <Screen>
      <PagedList
        testID="favorites-list"
        data={list.items}
        query={list}
        keyExtractor={(b) => b.id}
        emptyIcon="heart-outline"
        emptyTitle={t('business.noFavorites')}
        emptyMessage={t('business.noFavoritesHint')}
        renderItem={({ item }) => <BusinessCard business={item} onPress={() => router.push(`/business/${item.id}`)} />}
      />
    </Screen>
  );
}
