import React, { useCallback, useState } from 'react';
import { ActivityIndicator, FlatList, RefreshControl, StyleSheet, View, ListRenderItem } from 'react-native';
import { useTranslation } from 'react-i18next';
import { spacing, useTheme } from '@/theme';
import { errorMessage } from '@/utils/errors';
import { EmptyState, ErrorState, Loading } from './StateViews';
import type { Ionicons } from '@expo/vector-icons';

/** The subset of a TanStack infinite query result that {@link PagedList} needs. */
export interface PagedQuery {
  isLoading: boolean;
  isError: boolean;
  error: unknown;
  refetch: () => Promise<unknown>;
  hasNextPage: boolean | undefined;
  isFetchingNextPage: boolean;
  fetchNextPage: () => Promise<unknown>;
}

interface Props<T> {
  data: T[];
  query: PagedQuery;
  renderItem: ListRenderItem<T>;
  keyExtractor: (item: T) => string;
  header?: React.ReactElement | null;
  emptyIcon?: keyof typeof Ionicons.glyphMap;
  emptyTitle?: string;
  emptyMessage?: string;
  emptyActionLabel?: string;
  onEmptyAction?: () => void;
  testID?: string;
}

/**
 * Standard list for every listing screen: pull-down-to-refresh, lazy loading of the next page when the
 * user nears the end, and consistent loading / empty / error states.
 */
export function PagedList<T>({
  data,
  query,
  renderItem,
  keyExtractor,
  header,
  emptyIcon,
  emptyTitle,
  emptyMessage,
  emptyActionLabel,
  onEmptyAction,
  testID,
}: Props<T>) {
  const { t } = useTranslation();
  const { colors } = useTheme();
  const [refreshing, setRefreshing] = useState(false);

  const onRefresh = useCallback(async () => {
    setRefreshing(true);
    try {
      await query.refetch();
    } finally {
      setRefreshing(false);
    }
  }, [query]);

  const onEndReached = useCallback(() => {
    if (query.hasNextPage && !query.isFetchingNextPage && !query.isError) void query.fetchNextPage();
  }, [query]);

  let body: React.ReactElement | null = null;
  if (query.isLoading) body = <Loading fill={false} />;
  else if (query.isError && data.length === 0) body = <ErrorState message={errorMessage(query.error)} onRetry={() => void query.refetch()} />;
  else if (data.length === 0)
    body = (
      <EmptyState
        icon={emptyIcon}
        title={emptyTitle ?? t('common.noResults')}
        message={emptyMessage ?? t('common.noResultsHint')}
        actionLabel={emptyActionLabel}
        onAction={onEmptyAction}
      />
    );

  return (
    <FlatList
      testID={testID}
      data={body ? [] : data}
      keyExtractor={keyExtractor}
      renderItem={renderItem}
      ListHeaderComponent={header ?? undefined}
      ListEmptyComponent={body ?? undefined}
      ListFooterComponent={
        query.isFetchingNextPage ? (
          <View style={styles.footer} testID="loading-more">
            <ActivityIndicator color={colors.primary} />
          </View>
        ) : undefined
      }
      onEndReached={onEndReached}
      onEndReachedThreshold={0.4}
      refreshControl={<RefreshControl refreshing={refreshing} onRefresh={onRefresh} tintColor={colors.primary} colors={[colors.primary]} />}
      contentContainerStyle={styles.content}
      keyboardShouldPersistTaps="handled"
      keyboardDismissMode="on-drag"
    />
  );
}

const styles = StyleSheet.create({
  content: { padding: spacing.lg, paddingBottom: spacing.xxl, flexGrow: 1 },
  footer: { paddingVertical: spacing.lg },
});
