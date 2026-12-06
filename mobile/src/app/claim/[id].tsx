import React, { useState } from 'react';
import { Image, KeyboardAvoidingView, Linking, Platform, Pressable, ScrollView, StyleSheet, View } from 'react-native';
import { router, useLocalSearchParams } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useTranslation } from 'react-i18next';
import { ApiError } from '@/api/errors';
import type { Claim } from '@/api/types';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { Badge } from '@/components/Chips';
import { Card, Screen } from '@/components/Layout';
import { ErrorState, Loading } from '@/components/StateViews';
import { TextField } from '@/components/TextField';
import { config } from '@/config';
import { useClaim, useUpdateClaim } from '@/hooks/useClaims';
import { useAuth } from '@/store/auth';
import { radius, spacing, useTheme } from '@/theme';
import { toast } from '@/utils/toast';
import { errorMessage, fieldError } from '@/utils/errors';
import { pickDocuments } from '@/utils/pickers';
import { claimTone } from '@/utils/status';
import { uploadFiles } from '@/utils/upload';
import { blankToNull, isEmail } from '@/utils/validation';

interface DocItem {
  /** What gets saved: an object name for new uploads, or the (signed) URL of an existing document. */
  value: string;
  /** Link used to open / preview the document. */
  url: string;
  name: string;
  pdf: boolean;
}

const pathOf = (url: string) => url.split('?')[0];
const isPdf = (name: string) => name.toLowerCase().endsWith('.pdf');

const fromUrl = (url: string): DocItem => {
  const last = decodeURIComponent(pathOf(url).split('/').pop() ?? url);
  return { value: url, url, name: last, pdf: isPdf(last) };
};

function DocumentRow({ doc, onRemove }: { doc: DocItem; onRemove?: () => void }) {
  const { t } = useTranslation();
  const { colors } = useTheme();
  return (
    <View style={[styles.doc, { borderColor: colors.border, backgroundColor: colors.surface }]}>
      <Pressable
        accessibilityRole="button"
        accessibilityLabel={doc.name}
        onPress={() => void Linking.openURL(doc.url).catch(() => undefined)}
        style={styles.docMain}
      >
        {doc.pdf ? (
          <View style={[styles.thumb, { backgroundColor: colors.primarySoft }]}>
            <Ionicons name="document-text" size={22} color={colors.primary} />
          </View>
        ) : (
          <Image source={{ uri: doc.url }} style={styles.thumb} resizeMode="cover" accessibilityIgnoresInvertColors />
        )}
        <AppText numberOfLines={1} style={styles.docName}>
          {doc.name}
        </AppText>
      </Pressable>
      {onRemove ? (
        <Pressable testID={`claim-doc-remove-${doc.name}`} accessibilityRole="button" accessibilityLabel={t('upload.remove')} hitSlop={8} onPress={onRemove}>
          <Ionicons name="close-circle" size={22} color={colors.textSecondary} />
        </Pressable>
      ) : null}
    </View>
  );
}

function ClaimEditor({ claim }: { claim: Claim }) {
  const { t } = useTranslation();
  const update = useUpdateClaim(claim.id);
  const editable = claim.status === 'Pending';

  const [notes, setNotes] = useState(claim.notes ?? '');
  const [legalName, setLegalName] = useState(claim.legalName ?? '');
  const [contactPhone, setContactPhone] = useState(claim.contactPhone ?? '');
  const [contactEmail, setContactEmail] = useState(claim.contactEmail ?? '');
  const [emailError, setEmailError] = useState<string>();
  const [docs, setDocs] = useState<DocItem[]>(() => claim.documentUrls.map(fromUrl));
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState<string>();

  const addFiles = async () => {
    setError(undefined);
    try {
      const files = await pickDocuments(true);
      if (files.length === 0) return;

      setUploading(true);
      const outcome = await uploadFiles('ClaimDocument', files);
      // Uploads run in order and stop at the first failure, so results line up with the picked files.
      const added = outcome.uploaded.map<DocItem>((u, i) => ({
        value: u.objectName,
        url: u.signedUrl,
        name: files[i].name,
        pdf: files[i].mimeType === 'application/pdf' || isPdf(files[i].name),
      }));
      if (added.length > 0) setDocs((d) => [...d, ...added]);
      if (outcome.error) setError(outcome.error);
    } catch {
      setError(t('upload.failed'));
    } finally {
      setUploading(false);
    }
  };

  const save = () => {
    setError(undefined);
    setEmailError(undefined);
    if (contactEmail.trim() && !isEmail(contactEmail)) {
      setEmailError(t('auth.emailRequired'));
      return;
    }
    update.mutate(
      {
        notes: blankToNull(notes),
        legalName: blankToNull(legalName),
        contactPhone: blankToNull(contactPhone),
        contactEmail: blankToNull(contactEmail),
        documentUrls: docs.map((d) => d.value),
        rowVersion: claim.rowVersion,
      },
      {
        onSuccess: () => toast.success(t('claims.saved')),
        onError: (e) => {
          setEmailError(fieldError(e, 'contactEmail'));
          setError(e instanceof ApiError && e.isConflict ? t('errors.CONCURRENCY_CONFLICT') : errorMessage(e));
        },
      },
    );
  };

  return (
    <Card style={styles.section}>
      <AppText variant="heading">{t('claims.documents')}</AppText>
      {docs.length === 0 ? (
        <AppText tone="secondary">{t('claims.noDocuments')}</AppText>
      ) : (
        docs.map((doc, i) => (
          <DocumentRow key={`${doc.value}-${i}`} doc={doc} onRemove={editable ? () => setDocs((d) => d.filter((_, index) => index !== i)) : undefined} />
        ))
      )}

      {editable ? (
        <>
          <Button testID="claim-add-files" title={t('upload.addFiles')} icon="cloud-upload-outline" variant="outline" onPress={() => void addFiles()} loading={uploading} />
          <TextField
            testID="claim-legal-name"
            label={`${t('claims.legalName')} (${t('common.optional')})`}
            value={legalName}
            onChangeText={setLegalName}
            autoComplete="name"
            maxLength={200}
          />
          <TextField
            testID="claim-phone"
            label={`${t('claims.contactPhone')} (${t('common.optional')})`}
            value={contactPhone}
            onChangeText={setContactPhone}
            keyboardType="phone-pad"
            autoComplete="tel"
            maxLength={50}
          />
          <TextField
            testID="claim-email"
            label={`${t('claims.contactEmail')} (${t('common.optional')})`}
            value={contactEmail}
            onChangeText={setContactEmail}
            autoCapitalize="none"
            autoComplete="email"
            keyboardType="email-address"
            error={emailError}
          />
          <TextField
            testID="claim-notes"
            label={t('claims.notes')}
            placeholder={t('claims.notesPlaceholder')}
            value={notes}
            onChangeText={setNotes}
            multiline
            maxLength={4000}
          />
          {error ? (
            <AppText tone="danger" testID="claim-error">
              {error}
            </AppText>
          ) : null}
          <Button testID="claim-save" title={t('common.save')} onPress={save} loading={update.isPending} disabled={uploading} />
        </>
      ) : (
        <>
          <AppText variant="label" tone="secondary">
            {t('claims.legalName')}
          </AppText>
          <AppText>{claim.legalName || '—'}</AppText>
          <AppText variant="label" tone="secondary">
            {t('claims.contactPhone')}
          </AppText>
          <AppText>{claim.contactPhone || '—'}</AppText>
          <AppText variant="label" tone="secondary">
            {t('claims.contactEmail')}
          </AppText>
          <AppText>{claim.contactEmail || '—'}</AppText>
          <AppText variant="label" tone="secondary">
            {t('claims.notes')}
          </AppText>
          <AppText>{claim.notes || '—'}</AppText>
        </>
      )}
    </Card>
  );
}

export default function ClaimDetailScreen() {
  const { t } = useTranslation();
  const { colors } = useTheme();
  const { id } = useLocalSearchParams<{ id: string }>();
  const user = useAuth((s) => s.user);
  // Claims belong to an account: never ask the server for one while signed out.
  const claim = useClaim(user ? id : undefined);

  if (!user) {
    return (
      <Screen>
        <Card style={styles.guest}>
          <Ionicons name="lock-closed-outline" size={48} color={colors.textSecondary} />
          <AppText variant="heading">{t('auth.loginRequiredTitle')}</AppText>
          <AppText tone="secondary" style={styles.center}>
            {t('claims.loginRequired')}
          </AppText>
          <Button testID="claim-signin" title={t('auth.signIn')} onPress={() => router.push('/login')} style={styles.fullWidth} />
        </Card>
      </Screen>
    );
  }

  if (claim.isLoading) {
    return (
      <Screen>
        <Loading />
      </Screen>
    );
  }
  if (claim.isError || !claim.data) {
    return (
      <Screen>
        <ErrorState message={errorMessage(claim.error)} onRetry={() => void claim.refetch()} />
      </Screen>
    );
  }

  const data = claim.data;
  return (
    <Screen edges={['left', 'right', 'bottom']}>
      <KeyboardAvoidingView style={styles.flex} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
        <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
          <View testID="claim-support-notice" style={[styles.notice, { backgroundColor: colors.primarySoft, borderColor: colors.primary }]}>
            <View style={styles.noticeHeader}>
              <Ionicons name="information-circle" size={22} color={colors.primary} />
              <AppText style={styles.flex}>{t('claims.supportNotice')}</AppText>
            </View>
            {config.supportPhone || config.supportEmail ? (
              <View style={styles.noticeActions}>
                {config.supportPhone ? (
                  <Button
                    testID="claim-support-call"
                    title={t('claims.callSupport')}
                    icon="call-outline"
                    variant="outline"
                    onPress={() => void Linking.openURL(`tel:${config.supportPhone}`).catch(() => undefined)}
                    style={styles.noticeButton}
                  />
                ) : null}
                {config.supportEmail ? (
                  <Button
                    testID="claim-support-email"
                    title={t('claims.emailSupport')}
                    icon="mail-outline"
                    variant="outline"
                    onPress={() => void Linking.openURL(`mailto:${config.supportEmail}`).catch(() => undefined)}
                    style={styles.noticeButton}
                  />
                ) : null}
              </View>
            ) : null}
          </View>

          <Card style={styles.section}>
            <View style={styles.header}>
              <AppText variant="heading" style={styles.flex} numberOfLines={2} testID="claim-business">
                {data.businessName}
              </AppText>
              <Badge label={t(`claims.status_${data.status}`)} tone={claimTone[data.status]} />
            </View>
            <AppText variant="caption" tone="secondary">
              {t('claims.submittedOn')}: {new Date(data.createdAt).toLocaleDateString()}
            </AppText>
            {data.status === 'Pending' ? <AppText tone="secondary">{t('claims.detailIntro')}</AppText> : null}
            {data.status === 'Approved' ? <AppText tone="success">{t('claims.approvedMessage')}</AppText> : null}
            {data.status !== 'Pending' ? <AppText tone="secondary">{t('claims.locked')}</AppText> : null}
            {data.reviewNote ? (
              <AppText tone={data.status === 'Rejected' ? 'danger' : 'secondary'}>
                {t('claims.reviewNote')}: {data.reviewNote}
              </AppText>
            ) : null}
            <Button
              title={t('claims.openBusiness')}
              icon="storefront-outline"
              variant="ghost"
              onPress={() => router.push({ pathname: '/business/[id]', params: { id: data.businessId } })}
            />
          </Card>

          {/* Keyed by version so the editor re-initialises after a save / reload. */}
          <ClaimEditor key={`${data.id}:${data.rowVersion}`} claim={data} />
        </ScrollView>
      </KeyboardAvoidingView>
    </Screen>
  );
}

const styles = StyleSheet.create({
  flex: { flex: 1 },
  content: { padding: spacing.lg, paddingBottom: spacing.xxl, gap: spacing.md },
  section: { gap: spacing.md },
  header: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  guest: { margin: spacing.lg, alignItems: 'center', gap: spacing.md },
  center: { textAlign: 'center' },
  fullWidth: { alignSelf: 'stretch' },
  notice: { borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.md, padding: spacing.md, gap: spacing.md },
  noticeHeader: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm },
  noticeActions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  noticeButton: { flexGrow: 1, flexBasis: 140 },
  doc: { flexDirection: 'row', alignItems: 'center', gap: spacing.md, padding: spacing.sm, borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.md },
  docMain: { flex: 1, flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  docName: { flex: 1 },
  thumb: { width: 44, height: 44, borderRadius: radius.sm, alignItems: 'center', justifyContent: 'center' },
});
