import React from 'react';
import { useAppNavigation } from '@/navigation/types';
import { useTranslation } from 'react-i18next';
import { BusinessCard } from '@/components/BusinessCard';
import { Screen } from '@/components/Layout';
import { PagedList } from '@/components/PagedList';
import { EmptyState } from '@/components/StateViews';
import { useBusinessList } from '@/hooks/useBusinesses';
import { useAuth } from '@/store/auth';

export default function FavoritesScreen() {
  const navigation = useAppNavigation();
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
          onAction={() => navigation.navigate('Login')}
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
        renderItem={({ item }) => <BusinessCard business={item} onPress={() => navigation.navigate('BusinessDetail', { id: item.id, title: item.name })} />}
      />
    </Screen>
  );
}
