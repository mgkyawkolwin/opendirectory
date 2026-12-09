import React, { useEffect, useRef, useState } from 'react';
import { FlatList, Image, StyleSheet, View } from 'react-native';
import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { AppText } from '@/components/AppText';
import { BusinessCard } from '@/components/BusinessCard';
import { PagedList } from '@/components/PagedList';
import { Screen } from '@/components/Layout';
import { useBanners, useBusinessList } from '@/hooks/useBusinesses';
import type { Banner } from '@/api/types';
import { spacing, useTheme } from '@/theme';

/** Home tab: public businesses, newest first; the next page loads as the list is scrolled down. */
export default function HomeScreen() {
  const { t } = useTranslation();
  const list = useBusinessList('public', { sort: 'Newest' }, 'Home');
  const banners = useBanners();

  const header = (
    <View style={styles.header}>
      {banners.data?.map((banner) => <BannerEntry key={banner.id} banner={banner} />)}
      <AppText variant="heading">{t('home.recentBusinesses')}</AppText>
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
  bannerEntry: {
    borderRadius: 12,
    overflow: 'hidden',
    marginBottom: spacing.md,
  },
  bannerTitle: {
    position: 'absolute',
    bottom: 8,
    left: 8,
    right: 8,
    color: 'white',
  },
  bannerImage: {
    width: '100%',
    height: 300,
  },
});

function BannerEntry({ banner }: { banner: Banner }) {
  const { colors } = useTheme();
  const carouselRef = useRef<FlatList<string>>(null);
  const [carouselWidth, setCarouselWidth] = useState(0);
  const [activeIndex, setActiveIndex] = useState(0);

  useEffect(() => {
    if (banner.imageUrls.length < 2 || carouselWidth === 0) return;

    const timer = setInterval(() => {
      const nextIndex = (activeIndex + 1) % banner.imageUrls.length;
      setActiveIndex(nextIndex);
      try {
        carouselRef.current?.scrollToIndex({ index: nextIndex, animated: true });
      } catch {
        // The carousel may not be fully laid out yet; the next interval will retry.
      }
    }, 4000);

    return () => clearInterval(timer);
  }, [activeIndex, banner.imageUrls.length, carouselWidth]);

  if (banner.imageUrls.length === 1) {
    return (
      <View
        style={[styles.bannerEntry, { backgroundColor: colors.surface }]}
        onLayout={(event) => setCarouselWidth(event.nativeEvent.layout.width)}
      >
        {banner.title ? <AppText variant="label" style={styles.bannerTitle}>{banner.title}</AppText> : null}
        <Image testID={`banner-${banner.id}`} source={{ uri: banner.imageUrls[0] }} style={[styles.bannerImage, carouselWidth ? { width: carouselWidth } : null]} resizeMode="cover" />
      </View>
    );
  }

  return (
    <View
      style={[styles.bannerEntry, { backgroundColor: colors.surface }]}
      onLayout={(event) => setCarouselWidth(event.nativeEvent.layout.width)}
    >
      {banner.title ? <AppText variant="label" style={styles.bannerTitle}>{banner.title}</AppText> : null}
      <FlatList
        ref={carouselRef}
        testID={`banner-carousel-${banner.id}`}
        horizontal
        pagingEnabled
        showsHorizontalScrollIndicator={false}
        data={banner.imageUrls}
        keyExtractor={(url, index) => `${banner.id}-${index}-${url}`}
        getItemLayout={(_, index) => ({ length: carouselWidth, offset: carouselWidth * index, index })}
        onMomentumScrollEnd={(event) => {
          if (carouselWidth > 0) setActiveIndex(Math.round(event.nativeEvent.contentOffset.x / carouselWidth));
        }}
        renderItem={({ item, index }) => (
          <Image testID={`banner-${banner.id}-${index}`} source={{ uri: item }} style={[styles.bannerImage, carouselWidth ? { width: carouselWidth } : null]} resizeMode="cover" />
        )}
      />
    </View>
  );
}
