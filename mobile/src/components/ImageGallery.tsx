import React, { useRef, useState } from 'react';
import { FlatList, Image, LayoutChangeEvent, Modal, Pressable, StyleSheet, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { useTranslation } from 'react-i18next';
import { AppText } from '@/components/AppText';
import { radius, spacing, useTheme } from '@/theme';

const COLUMNS = 3;
const THUMB_WIDTH = 72;
const THUMB_HEIGHT = 54;

interface Props {
  images: string[];
}

/** Uniform grid of image tiles; tapping one opens a viewer with prev/next buttons and a thumbnail strip. */
export function ImageGallery({ images }: Props) {
  const { t } = useTranslation();
  const { colors } = useTheme();
  const insets = useSafeAreaInsets();
  const [gridWidth, setGridWidth] = useState(0);
  const [active, setActive] = useState<number | null>(null);
  const [viewerWidth, setViewerWidth] = useState(0);
  const stripRef = useRef<FlatList<string>>(null);

  if (images.length === 0) return null;

  const tile = gridWidth > 0 ? Math.floor((gridWidth - spacing.sm * (COLUMNS - 1)) / COLUMNS) : 0;
  const stageHeight = Math.round(viewerWidth * 0.75);

  const select = (index: number) => {
    setActive(index);
    stripRef.current?.scrollToIndex({ index, animated: true, viewPosition: 0.5 });
  };
  const prev = () => active !== null && select((active - 1 + images.length) % images.length);
  const next = () => active !== null && select((active + 1) % images.length);

  const onGridLayout = (e: LayoutChangeEvent) => setGridWidth(e.nativeEvent.layout.width);
  const onViewerLayout = (e: LayoutChangeEvent) => setViewerWidth(e.nativeEvent.layout.width);

  return (
    <View>
      <View testID="gallery-grid" style={styles.grid} onLayout={onGridLayout}>
        {tile > 0
          ? images.map((uri, i) => (
              <Pressable
                key={`${uri}-${i}`}
                testID={`gallery-tile-${i}`}
                accessibilityRole="imagebutton"
                accessibilityLabel={`${t('business.gallery')} ${i + 1}`}
                onPress={() => setActive(i)}
                style={({ pressed }) => [
                  styles.tile,
                  { width: tile, height: Math.round(tile * 0.75), borderColor: colors.border, backgroundColor: colors.surfaceAlt, opacity: pressed ? 0.8 : 1 },
                ]}
              >
                <Image source={{ uri }} style={styles.fill} resizeMode="cover" accessibilityIgnoresInvertColors />
              </Pressable>
            ))
          : null}
      </View>

      <Modal visible={active !== null} transparent animationType="fade" onRequestClose={() => setActive(null)} statusBarTranslucent>
        <View style={[styles.backdrop, { paddingTop: insets.top + spacing.md, paddingBottom: insets.bottom + spacing.md }]}>
          <Pressable
            testID="gallery-close"
            accessibilityRole="button"
            accessibilityLabel={t('common.close')}
            onPress={() => setActive(null)}
            style={[styles.close, { top: insets.top + spacing.md }]}
            hitSlop={8}
          >
            <Ionicons name="close" size={24} color="#FFFFFF" />
          </Pressable>

          <View testID="gallery-viewer" style={styles.content} onLayout={onViewerLayout}>
            {active !== null && viewerWidth > 0 ? (
              <>
                <View style={[styles.stage, { height: stageHeight }]}>
                  <Image source={{ uri: images[active] }} style={styles.fill} resizeMode="contain" accessibilityIgnoresInvertColors />
                  {images.length > 1 ? (
                    <>
                      <Pressable testID="gallery-prev" accessibilityRole="button" accessibilityLabel="Previous" onPress={prev} style={[styles.nav, styles.navLeft]}>
                        <Ionicons name="chevron-back" size={26} color="#111827" />
                      </Pressable>
                      <Pressable testID="gallery-next" accessibilityRole="button" accessibilityLabel="Next" onPress={next} style={[styles.nav, styles.navRight]}>
                        <Ionicons name="chevron-forward" size={26} color="#111827" />
                      </Pressable>
                    </>
                  ) : null}
                  <View style={styles.counter}>
                    <AppText variant="caption" style={styles.counterText}>
                      {`${active + 1} / ${images.length}`}
                    </AppText>
                  </View>
                </View>

                <FlatList
                  ref={stripRef}
                  data={images}
                  horizontal
                  showsHorizontalScrollIndicator={false}
                  keyExtractor={(uri, i) => `${uri}-${i}`}
                  contentContainerStyle={styles.strip}
                  initialScrollIndex={active}
                  getItemLayout={(_, index) => ({ length: THUMB_WIDTH + spacing.sm, offset: (THUMB_WIDTH + spacing.sm) * index, index })}
                  onScrollToIndexFailed={() => undefined}
                  renderItem={({ item, index }) => (
                    <Pressable
                      testID={`gallery-thumb-${index}`}
                      accessibilityRole="imagebutton"
                      accessibilityLabel={`${t('business.gallery')} ${index + 1}`}
                      onPress={() => select(index)}
                      style={[
                        styles.thumb,
                        { borderColor: index === active ? colors.primary : 'transparent', opacity: index === active ? 1 : 0.6 },
                      ]}
                    >
                      <Image source={{ uri: item }} style={styles.fill} resizeMode="cover" accessibilityIgnoresInvertColors />
                    </Pressable>
                  )}
                />
              </>
            ) : null}
          </View>
        </View>
      </Modal>
    </View>
  );
}

const styles = StyleSheet.create({
  fill: { width: '100%', height: '100%' },
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  tile: { borderRadius: radius.md, borderWidth: StyleSheet.hairlineWidth, overflow: 'hidden' },
  backdrop: { flex: 1, backgroundColor: 'rgba(0, 0, 0, 0.92)', justifyContent: 'center', paddingHorizontal: spacing.md },
  close: {
    position: 'absolute',
    right: spacing.md,
    zIndex: 10,
    width: 40,
    height: 40,
    borderRadius: radius.pill,
    backgroundColor: 'rgba(255, 255, 255, 0.18)',
    alignItems: 'center',
    justifyContent: 'center',
  },
  content: { width: '100%', gap: spacing.md },
  stage: { width: '100%', borderRadius: radius.lg, overflow: 'hidden', backgroundColor: '#000000' },
  nav: {
    position: 'absolute',
    top: '50%',
    marginTop: -22,
    width: 44,
    height: 44,
    borderRadius: radius.pill,
    backgroundColor: 'rgba(255, 255, 255, 0.85)',
    alignItems: 'center',
    justifyContent: 'center',
  },
  navLeft: { left: spacing.sm },
  navRight: { right: spacing.sm },
  counter: {
    position: 'absolute',
    right: spacing.sm,
    bottom: spacing.sm,
    paddingHorizontal: spacing.sm,
    paddingVertical: 2,
    borderRadius: radius.pill,
    backgroundColor: 'rgba(0, 0, 0, 0.55)',
  },
  counterText: { color: '#FFFFFF' },
  strip: { gap: spacing.sm, paddingVertical: spacing.xs },
  thumb: { width: THUMB_WIDTH, height: THUMB_HEIGHT, borderRadius: radius.sm, borderWidth: 2, overflow: 'hidden' },
});
