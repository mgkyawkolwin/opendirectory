import React, { useState } from 'react';
import { ActivityIndicator, Image, LayoutChangeEvent, Pressable, StyleSheet, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useTranslation } from 'react-i18next';
import { radius, spacing, useTheme } from '@/theme';
import { pickImages } from '@/utils/pickers';
import { uploadFiles } from '@/utils/upload';
import { AppText } from './AppText';

const COLUMNS = 3;

export interface GalleryItem {
  /** What gets saved: an object name for new uploads, or the URL of an existing image. */
  value: string;
  /** URL used to display the tile. */
  preview: string;
}

interface Props {
  items: GalleryItem[];
  onChange: (items: GalleryItem[]) => void;
  max?: number;
  testID?: string;
}

/** Grid of equal tiles with remove buttons and an "add" tile that uploads one or more pictures. */
export function GalleryUploader({ items, onChange, max = 30, testID }: Props) {
  const { t } = useTranslation();
  const { colors } = useTheme();
  const [width, setWidth] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string>();

  const tile = width > 0 ? Math.floor((width - spacing.sm * (COLUMNS - 1)) / COLUMNS) : 0;
  const tileStyle = { width: tile, height: Math.round(tile * 0.75) };
  const canAdd = items.length < max;

  const add = async () => {
    setError(undefined);
    try {
      const files = (await pickImages(true)).slice(0, max - items.length);
      if (files.length === 0) return;

      setBusy(true);
      const outcome = await uploadFiles('Gallery', files);
      if (outcome.uploaded.length > 0) {
        onChange([...items, ...outcome.uploaded.map((u) => ({ value: u.objectName, preview: u.signedUrl }))]);
      }
      if (outcome.error) setError(outcome.error);
    } catch {
      setError(t('upload.failed'));
    } finally {
      setBusy(false);
    }
  };

  const remove = (index: number) => onChange(items.filter((_, i) => i !== index));

  return (
    <View testID={testID} style={styles.wrapper}>
      <AppText variant="label" tone="secondary" style={styles.label}>
        {t('business.gallery')} ({items.length}/{max})
      </AppText>
      <View style={styles.grid} onLayout={(e: LayoutChangeEvent) => setWidth(e.nativeEvent.layout.width)}>
        {tile > 0
          ? items.map((item, index) => (
              <View key={`${item.value}-${index}`} style={[tileStyle, styles.tile, { borderColor: colors.border, backgroundColor: colors.surfaceAlt }]}>
                <Image source={{ uri: item.preview }} style={styles.image} resizeMode="cover" accessibilityIgnoresInvertColors />
                <Pressable
                  testID={`gallery-remove-${index}`}
                  accessibilityRole="button"
                  accessibilityLabel={t('upload.remove')}
                  hitSlop={6}
                  onPress={() => remove(index)}
                  style={styles.remove}
                >
                  <Ionicons name="close" size={16} color="#FFFFFF" />
                </Pressable>
              </View>
            ))
          : null}
        {tile > 0 && canAdd ? (
          <Pressable
            testID="gallery-add"
            accessibilityRole="button"
            accessibilityLabel={t('upload.addImages')}
            disabled={busy}
            onPress={() => void add()}
            style={[tileStyle, styles.tile, styles.add, { borderColor: colors.primary, backgroundColor: colors.primarySoft }]}
          >
            {busy ? <ActivityIndicator color={colors.primary} /> : <Ionicons name="add" size={32} color={colors.primary} />}
          </Pressable>
        ) : null}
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
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  tile: { borderRadius: radius.md, borderWidth: StyleSheet.hairlineWidth, overflow: 'hidden' },
  image: { width: '100%', height: '100%' },
  add: { borderStyle: 'dashed', borderWidth: 1.5, alignItems: 'center', justifyContent: 'center' },
  remove: {
    position: 'absolute',
    top: 4,
    right: 4,
    width: 24,
    height: 24,
    borderRadius: 12,
    backgroundColor: 'rgba(0,0,0,0.65)',
    alignItems: 'center',
    justifyContent: 'center',
  },
  error: { marginTop: spacing.xs },
});
