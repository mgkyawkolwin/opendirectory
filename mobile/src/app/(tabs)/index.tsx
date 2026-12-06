import React from 'react';
import { StyleSheet, View } from 'react-native';
import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { AppText } from '@/components/AppText';
import { BusinessCard } from '@/components/BusinessCard';
import { PagedList } from '@/components/PagedList';
import { Screen } from '@/components/Layout';
import { useBusinessList } from '@/hooks/useBusinesses';
import { spacing } from '@/theme';

/** Home tab: public businesses, newest first; the next page loads as the list is scrolled down. */
export default function HomeScreen() {
  const { t } = useTranslation();
  const list = useBusinessList('public', { sort: 'Newest' }, 'Home');

  const header = (
    <View style={styles.header}>
      <AppText variant="heading">{t('home.recentlyAdded')}</AppText>
    </View>
  );

  return (
    <Screen>
      <PagedList
        testID="home-list"
        data={list.items}
        query={list}
        keyExtractor={(b) => b.id}
        header={header}
        renderItem={({ item }) => <BusinessCard business={item} onPress={() => router.push(`/business/${item.id}`)} />}
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  header: { gap: spacing.md, marginBottom: spacing.md },
});
