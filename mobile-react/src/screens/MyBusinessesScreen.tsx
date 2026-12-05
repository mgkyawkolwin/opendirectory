import React from 'react';
import { useAppNavigation } from '@/navigation/types';
import { useTranslation } from 'react-i18next';
import { BusinessCard } from '@/components/BusinessCard';
import { Button } from '@/components/Button';
import { Screen } from '@/components/Layout';
import { PagedList } from '@/components/PagedList';
import { useBusinessList } from '@/hooks/useBusinesses';

export default function MyBusinessesScreen() {
  const navigation = useAppNavigation();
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
        onEmptyAction={() => navigation.navigate('BusinessForm')}
        header={list.items.length > 0 ? <Button title={t('profile.addBusiness')} icon="add-circle-outline" variant="secondary" onPress={() => navigation.navigate('BusinessForm')} style={{ marginBottom: 12 }} /> : null}
        renderItem={({ item }) => <BusinessCard business={item} showStatus onPress={() => navigation.navigate('BusinessDetail', { id: item.id, title: item.name })} />}
      />
    </Screen>
  );
}
