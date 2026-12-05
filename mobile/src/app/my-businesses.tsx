import React from 'react';
import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { BusinessCard } from '@/components/BusinessCard';
import { Button } from '@/components/Button';
import { Screen } from '@/components/Layout';
import { PagedList } from '@/components/PagedList';
import { useBusinessList } from '@/hooks/useBusinesses';

export default function MyBusinessesScreen() {
  const { t } = useTranslation();
  const list = useBusinessList('mine', {}, 'MyBusinesses');

  return (
    <Screen>
      <PagedList
        testID="mine-list"
        data={list.items}
        query={list}
        keyExtractor={(b) => b.id}
        emptyIcon="storefront-outline"
        emptyTitle={t('business.noMine')}
        emptyMessage={t('business.noMineHint')}
        emptyActionLabel={t('profile.addBusiness')}
        onEmptyAction={() => router.push('/business/form')}
        header={list.items.length > 0 ? <Button title={t('profile.addBusiness')} icon="add-circle-outline" variant="secondary" onPress={() => router.push('/business/form')} style={{ marginBottom: 12 }} /> : null}
        renderItem={({ item }) => <BusinessCard business={item} showStatus onPress={() => router.push(`/business/${item.id}`)} />}
      />
    </Screen>
  );
}
