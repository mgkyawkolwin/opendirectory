import React, { useState } from 'react';
import { ScrollView, StyleSheet, View } from 'react-native';
import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { AppText } from '@/components/AppText';
import { BusinessCard } from '@/components/BusinessCard';
import { Chip } from '@/components/Chips';
import { PagedList } from '@/components/PagedList';
import { Screen } from '@/components/Layout';
import { SearchBar } from '@/components/SearchBar';
import { useBusinessList } from '@/hooks/useBusinesses';
import { useCategories } from '@/hooks/useCatalog';
import { localizedName } from '@/i18n';
import { usePreferences } from '@/store/preferences';
import { spacing } from '@/theme';

export default function HomeScreen() {
  const { t } = useTranslation();
  const language = usePreferences((s) => s.language);
  const [search, setSearch] = useState('');
  const categories = useCategories();
  const list = useBusinessList('public', { sort: 'Newest' }, 'Home');

  const header = (
    <View style={styles.header}>
      <AppText variant="title">{t('home.greeting')}</AppText>
      <SearchBar
        testID="home-search"
        value={search}
        onChangeText={setSearch}
        placeholder={t('home.searchPlaceholder')}
        onSubmit={() => router.navigate({ pathname: '/explore', params: { search } })}
      />
      <AppText variant="heading">{t('home.categories')}</AppText>
      <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.chips}>
        {(categories.data ?? []).map((c) => (
          <Chip
            key={c.id}
            label={localizedName(c, language)}
            onPress={() => router.navigate({ pathname: '/explore', params: { categoryId: c.id } })}
          />
        ))}
      </ScrollView>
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
  chips: { gap: spacing.sm, paddingRight: spacing.lg },
});
