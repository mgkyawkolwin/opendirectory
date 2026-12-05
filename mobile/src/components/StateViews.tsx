import React from 'react';
import { ActivityIndicator, StyleSheet, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useTranslation } from 'react-i18next';
import { spacing, useTheme } from '@/theme';
import { AppText } from './AppText';
import { Button } from './Button';

interface EmptyProps {
  icon?: keyof typeof Ionicons.glyphMap;
  title: string;
  message?: string;
  actionLabel?: string;
  onAction?: () => void;
}

export function EmptyState({ icon = 'search-outline', title, message, actionLabel, onAction }: EmptyProps) {
  const { colors } = useTheme();
  return (
    <View style={styles.center} testID="empty-state">
      <Ionicons name={icon} size={48} color={colors.placeholder} />
      <AppText variant="heading" style={styles.title}>
        {title}
      </AppText>
      {message ? (
        <AppText tone="secondary" style={styles.message}>
          {message}
        </AppText>
      ) : null}
      {actionLabel && onAction ? <Button title={actionLabel} onPress={onAction} style={styles.action} /> : null}
    </View>
  );
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  const { t } = useTranslation();
  const { colors } = useTheme();
  return (
    <View style={styles.center} testID="error-state">
      <Ionicons name="cloud-offline-outline" size={48} color={colors.danger} />
      <AppText variant="heading" style={styles.title}>
        {t('errors.title')}
      </AppText>
      <AppText tone="secondary" style={styles.message}>
        {message}
      </AppText>
      {onRetry ? <Button title={t('common.retry')} onPress={onRetry} variant="secondary" style={styles.action} /> : null}
    </View>
  );
}

export function Loading({ fill = true }: { fill?: boolean }) {
  const { colors } = useTheme();
  return (
    <View style={[styles.center, fill && styles.fill]} testID="loading">
      <ActivityIndicator size="large" color={colors.primary} />
    </View>
  );
}

const styles = StyleSheet.create({
  center: { alignItems: 'center', justifyContent: 'center', padding: spacing.xxl, gap: spacing.sm },
  fill: { flex: 1 },
  title: { textAlign: 'center', marginTop: spacing.sm },
  message: { textAlign: 'center' },
  action: { marginTop: spacing.md, minWidth: 160 },
});
