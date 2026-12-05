import React, { useMemo, useState } from 'react';
import { useAppNavigation, useTabNavigation, TabParamList } from '@/navigation/types';
import { RouteProp, useRoute } from '@react-navigation/native';
import { StyleSheet, View } from 'react-native';
import { useTranslation } from 'react-i18next';
import { BusinessCard } from '@/components/BusinessCard';
import { Button } from '@/components/Button';
import { Screen } from '@/components/Layout';
import { PagedList } from '@/components/PagedList';
import { SearchBar } from '@/components/SearchBar';
import { SelectField, SelectOption } from '@/components/SelectSheet';
import { useBusinessList } from '@/hooks/useBusinesses';
import { useCategoryOptions, useCountryOptions } from '@/hooks/useCatalog';
import { useDebounced } from '@/hooks/useHelpers';
import type { BusinessListParams, BusinessSort } from '@/api/types';
import { spacing } from '@/theme';

const SORTS: BusinessSort[] = ['Newest', 'TopRated', 'MostLiked', 'Name'];

export default function ExploreScreen() {
  const navigation = useAppNavigation();
  const tabs = useTabNavigation();
  const { t } = useTranslation();
  const params = useRoute<RouteProp<TabParamList, 'Explore'>>().params ?? {};

  const [search, setSearch] = useState(params.search ?? '');
  const [categoryId, setCategoryId] = useState(params.categoryId ?? '');
  const [countryCode, setCountryCode] = useState('');
  const [minRating, setMinRating] = useState('');
  const [sort, setSort] = useState<BusinessSort>('Newest');

  // Home passes a search text or category when navigating here; adopt new values as they arrive.
  const [seen, setSeen] = useState({ search: params.search, categoryId: params.categoryId });
  if (seen.search !== params.search || seen.categoryId !== params.categoryId) {
    setSeen({ search: params.search, categoryId: params.categoryId });
    if (params.search !== undefined) setSearch(params.search);
    if (params.categoryId !== undefined) setCategoryId(params.categoryId);
  }

  const debouncedSearch = useDebounced(search.trim());
  const filters: BusinessListParams = {
    search: debouncedSearch || undefined,
    categoryId: categoryId || undefined,
    countryCode: countryCode || undefined,
    minRating: minRating ? Number(minRating) : undefined,
    sort,
  };
  const list = useBusinessList('public', filters, 'Explore');

  const categoryOptions = useCategoryOptions(t('explore.allCategories'));
  const countryOptions = useCountryOptions(t('explore.allCountries'));
  const sortOptions = useMemo<SelectOption[]>(() => SORTS.map((s) => ({ value: s, label: t(`sort.${s}`) })), [t]);
  const ratingOptions = useMemo<SelectOption[]>(
    () => [
      { value: '', label: t('explore.anyRating') },
      ...[4, 3, 2, 1].map((n) => ({ value: String(n), label: t('explore.ratingAndUp', { count: n }) })),
    ],
    [t],
  );

  const hasFilters = !!(search || categoryId || countryCode || minRating || sort !== 'Newest');
  const clear = () => {
    setSearch('');
    setCategoryId('');
    setCountryCode('');
    setMinRating('');
    setSort('Newest');
    tabs.setParams({ search: undefined, categoryId: undefined });
  };

  const header = (
    <View style={styles.header}>
      <SearchBar testID="explore-search" value={search} onChangeText={setSearch} placeholder={t('explore.searchPlaceholder')} />
      <View style={styles.row}>
        <SelectField
          compact
          testID="filter-category"
          title={t('explore.category')}
          placeholder={t('explore.category')}
          options={categoryOptions}
          value={categoryId}
          onChange={setCategoryId}
          searchable
          searchPlaceholder={t('explore.searchCategory')}
        />
        <SelectField
          compact
          testID="filter-country"
          title={t('explore.country')}
          placeholder={t('explore.country')}
          options={countryOptions}
          value={countryCode}
          onChange={setCountryCode}
          searchable
          searchPlaceholder={t('explore.searchCountry')}
        />
      </View>
      <View style={styles.row}>
        <SelectField compact testID="filter-sort" title={t('explore.sortBy')} placeholder={t('explore.sortBy')} options={sortOptions} value={sort} onChange={(v) => setSort(v as BusinessSort)} />
        <SelectField compact testID="filter-rating" title={t('explore.minRating')} placeholder={t('explore.minRating')} options={ratingOptions} value={minRating} onChange={setMinRating} />
      </View>
      {hasFilters ? <Button title={t('explore.clearFilters')} variant="ghost" icon="close-circle-outline" onPress={clear} /> : null}
    </View>
  );

  return (
    <Screen>
      <PagedList
        testID="explore-list"
        data={list.items}
        query={list}
        keyExtractor={(b) => b.id}
        header={header}
        renderItem={({ item }) => <BusinessCard business={item} onPress={() => navigation.navigate('BusinessDetail', { id: item.id, title: item.name })} />}
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  header: { marginBottom: spacing.md, gap: spacing.md },
  row: { flexDirection: 'row', gap: spacing.md },
});
