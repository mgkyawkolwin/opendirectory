import React from 'react';
import { Pressable, StyleSheet, View } from 'react-native';
import { router } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useTranslation } from 'react-i18next';
import type { Claim } from '@/api/types';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { Badge } from '@/components/Chips';
import { Card, Screen } from '@/components/Layout';
import { PagedList } from '@/components/PagedList';
import { useClaims } from '@/hooks/useClaims';
import { useAuth } from '@/store/auth';
import { spacing, useTheme } from '@/theme';
import { claimTone } from '@/utils/status';

function ClaimRow({ claim }: { claim: Claim }) {
  const { t } = useTranslation();
  const { colors } = useTheme();
  return (
    <Pressable
      testID={`claim-row-${claim.id}`}
      accessibilityRole="button"
      onPress={() => router.push({ pathname: '/claim/[id]', params: { id: claim.id } })}
      style={({ pressed }) => [{ opacity: pressed ? 0.85 : 1 }, styles.row]}
    >
      <Card style={styles.card}>
        <View style={[styles.icon, { backgroundColor: colors.primarySoft }]}>
          <Ionicons name="document-text-outline" size={22} color={colors.primary} />
        </View>
        <View style={styles.text}>
          <AppText variant="label" numberOfLines={1}>
            {claim.businessName}
          </AppText>
          <AppText variant="caption" tone="secondary">
            {t('claims.submittedOn')}: {new Date(claim.createdAt).toLocaleDateString()} · {claim.documentUrls.length} {t('claims.documents').toLowerCase()}
          </AppText>
        </View>
        <Badge label={t(`claims.status_${claim.status}`)} tone={claimTone[claim.status]} />
      </Card>
    </Pressable>
  );
}

export default function ClaimsScreen() {
  const { t } = useTranslation();
  const user = useAuth((s) => s.user);
  const claims = useClaims(!!user);

  if (!user) {
    return (
      <Screen>
        <Card style={styles.guest}>
          <Ionicons name="document-text-outline" size={56} color="#8A94A8" />
          <AppText variant="heading">{t('claims.guestTitle')}</AppText>
          <AppText tone="secondary" style={styles.center}>
            {t('claims.guestMessage')}
          </AppText>
          <Button testID="claims-signin" title={t('auth.signIn')} onPress={() => router.push('/login')} style={styles.fullWidth} />
        </Card>
      </Screen>
    );
  }

  return (
    <Screen>
      <PagedList
        testID="claims-list"
        data={claims.items}
        query={claims}
        keyExtractor={(c) => c.id}
        emptyIcon="document-text-outline"
        emptyTitle={t('claims.empty')}
        emptyMessage={t('claims.emptyHint')}
        renderItem={({ item }) => <ClaimRow claim={item} />}
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  row: { marginBottom: spacing.md },
  card: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  icon: { width: 44, height: 44, borderRadius: 22, alignItems: 'center', justifyContent: 'center' },
  text: { flex: 1, gap: 2 },
  guest: { margin: spacing.lg, alignItems: 'center', gap: spacing.md },
  center: { textAlign: 'center' },
  fullWidth: { alignSelf: 'stretch' },
});
