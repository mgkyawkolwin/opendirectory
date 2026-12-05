import React, { useState } from 'react';
import { ActivityIndicator, Image, Pressable, StyleSheet, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useTranslation } from 'react-i18next';
import type { MediaKind } from '@/api/types';
import { radius, spacing, useTheme } from '@/theme';
import { pickImages } from '@/utils/pickers';
import { uploadFiles } from '@/utils/upload';
import { AppText } from './AppText';
import { Button } from './Button';

interface Props {
  label: string;
  kind: MediaKind;
  /** Stored value: an object name, or an http(s) URL for an existing image. Empty when there is none. */
  value: string;
  onChange: (value: string) => void;
  shape?: 'wide' | 'square' | 'round';
  testID?: string;
}

const isUrl = (value: string) => /^https?:\/\//i.test(value);

/** Single-image upload control (header, logo, avatar, ID photo…): preview + choose / replace / remove. */
export function ImageUploadField({ label, kind, value, onChange, shape = 'wide', testID }: Props) {
  const { t } = useTranslation();
  const { colors } = useTheme();
  const [uploaded, setUploaded] = useState<{ objectName: string; url: string } | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string>();

  // A freshly uploaded object name has no URL of its own, so its signed preview URL is remembered.
  const shown = value ? (uploaded?.objectName === value ? uploaded.url : isUrl(value) ? value : undefined) : undefined;

  const choose = async () => {
    setError(undefined);
    try {
      const files = await pickImages(false);
      if (files.length === 0) return;

      setBusy(true);
      const outcome = await uploadFiles(kind, files);
      if (outcome.uploaded[0]) {
        const { objectName, signedUrl } = outcome.uploaded[0];
        setUploaded({ objectName, url: signedUrl });
        onChange(objectName);
      }
      if (outcome.error) setError(outcome.error);
    } catch {
      setError(t('upload.failed'));
    } finally {
      setBusy(false);
    }
  };

  const box = shape === 'wide' ? styles.wide : shape === 'round' ? styles.round : styles.square;

  return (
    <View style={styles.wrapper} testID={testID}>
      <AppText variant="label" tone="secondary" style={styles.label}>
        {label}
      </AppText>
      <View style={[box, { backgroundColor: colors.surfaceAlt, borderColor: colors.border }]}>
        {shown ? (
          <Image source={{ uri: shown }} style={styles.image} resizeMode="cover" accessibilityIgnoresInvertColors />
        ) : (
          <Pressable style={styles.placeholder} onPress={() => void choose()} accessibilityRole="button" accessibilityLabel={label}>
            <Ionicons name="image-outline" size={32} color={colors.placeholder} />
          </Pressable>
        )}
        {busy ? (
          <View style={styles.busy}>
            <ActivityIndicator color="#FFFFFF" />
          </View>
        ) : null}
      </View>
      <View style={styles.actions}>
        <Button
          testID={testID ? `${testID}-choose` : undefined}
          title={value ? t('upload.change') : t('upload.choose')}
          icon="cloud-upload-outline"
          variant="outline"
          onPress={() => void choose()}
          disabled={busy}
          style={styles.action}
        />
        {value ? <Button title={t('upload.remove')} icon="trash-outline" variant="ghost" onPress={() => onChange('')} disabled={busy} /> : null}
      </View>
      {error ? (
        <AppText variant="caption" tone="danger" style={styles.error}>
          {error}
        </AppText>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  wrapper: { marginBottom: spacing.lg },
  label: { marginBottom: spacing.xs },
  wide: { width: '100%', aspectRatio: 16 / 9, borderRadius: radius.md, borderWidth: 1, overflow: 'hidden' },
  square: { width: 120, height: 120, borderRadius: radius.md, borderWidth: 1, overflow: 'hidden' },
  round: { width: 96, height: 96, borderRadius: 48, borderWidth: 1, overflow: 'hidden' },
  image: { width: '100%', height: '100%' },
  placeholder: { flex: 1, alignItems: 'center', justifyContent: 'center' },
  busy: { ...StyleSheet.absoluteFill, backgroundColor: 'rgba(0,0,0,0.45)', alignItems: 'center', justifyContent: 'center' },
  actions: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, marginTop: spacing.sm },
  action: { flexShrink: 1 },
  error: { marginTop: spacing.xs },
});
