import React from 'react';
import { act, fireEvent, render, screen, waitFor } from '@testing-library/react-native';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import '@/i18n';
import ExploreScreen from '@/screens/ExploreScreen';
import { businessApi, catalogApi } from '@/api/endpoints';
import type { BusinessSummary, PagedResult } from '@/api/types';

jest.mock('@react-navigation/native', () => ({
  useNavigation: () => ({ navigate: jest.fn(), setParams: jest.fn() }),
  useRoute: () => ({ params: {} }),
  createNavigationContainerRef: () => ({}),
}));

jest.mock('@/api/endpoints', () => ({
  businessApi: { list: jest.fn() },
  catalogApi: { categories: jest.fn(), countries: jest.fn() },
}));

const list = businessApi.list as jest.Mock;

const make = (n: number): BusinessSummary => ({
  id: `b${n}`, name: `Business ${n}`, categoryId: 'c1', categoryNameEn: 'Restaurants', categoryNameMy: 'စားသောက်ဆိုင်',
  city: 'Yangon', countryCode: 'MM', bannerImageUrl: null, logoImageUrl: null, ratingAvg: 0, ratingCount: 0, likeCount: 0, status: 'Approved',
  isLiked: false, isFavorite: false,
});

const page = (items: BusinessSummary[], pageNo: number, hasMore: boolean): PagedResult<BusinessSummary> => ({
  items, page: pageNo, pageSize: 20, totalCount: 40, hasMore,
});

function renderExplore() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false, gcTime: 0 } } });
  return render(
    <QueryClientProvider client={client}>
      <ExploreScreen />
    </QueryClientProvider>,
  );
}

beforeEach(() => {
  list.mockReset();
  (catalogApi.categories as jest.Mock).mockResolvedValue([{ id: 'c1', nameEn: 'Restaurants', nameMy: 'စားသောက်ဆိုင်', icon: null }]);
  (catalogApi.countries as jest.Mock).mockResolvedValue([
    { id: 'k1', code: 'MM', nameEn: 'Myanmar', nameMy: 'မြန်မာ' },
    { id: 'k2', code: 'TH', nameEn: 'Thailand', nameMy: 'ထိုင်း' },
  ]);
});

describe('Explore screen', () => {
  it('loads the first page, then lazy-loads the next page when scrolled to the end', async () => {
    list
      .mockResolvedValueOnce(page([make(1), make(2)], 1, true))
      .mockResolvedValueOnce(page([make(3)], 2, false));

    await renderExplore();
    expect(await screen.findByText('Business 1')).toBeTruthy();
    expect(list).toHaveBeenCalledWith('public', expect.objectContaining({ sort: 'Newest' }), 1, 'Explore');

    await fireEvent(screen.getByTestId('explore-list'), 'endReached');

    expect(await screen.findByText('Business 3')).toBeTruthy();
    expect(list).toHaveBeenLastCalledWith('public', expect.anything(), 2, 'Explore');
  });

  it('refetches on pull-down refresh', async () => {
    list.mockResolvedValue(page([make(1)], 1, false));
    await renderExplore();
    await screen.findByText('Business 1');
    list.mockClear();

    await act(async () => {
      await screen.getByTestId('explore-list').props.refreshControl.props.onRefresh();
    });

    expect(list).toHaveBeenCalledTimes(1);
  });

  it('applies a country filter chosen from the slide-up sheet', async () => {
    list.mockResolvedValue(page([make(1)], 1, false));
    await renderExplore();
    await screen.findByText('Business 1');

    await fireEvent.press(screen.getByTestId('filter-country'));
    expect(await screen.findByTestId('select-sheet')).toBeTruthy();
    await fireEvent.press(await screen.findByTestId('option-TH'));

    await waitFor(() =>
      expect(list).toHaveBeenCalledWith('public', expect.objectContaining({ countryCode: 'TH' }), 1, 'Explore'),
    );
  });

  it('shows the empty state when nothing matches', async () => {
    list.mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0, hasMore: false });
    await renderExplore();
    expect(await screen.findByText('No results found')).toBeTruthy();
  });

  it('shows a retryable error state when the API fails', async () => {
    list.mockRejectedValueOnce(new Error('boom')).mockResolvedValue(page([make(1)], 1, false));
    await renderExplore();

    expect(await screen.findByTestId('error-state')).toBeTruthy();
    await fireEvent.press(screen.getByText('Try again'));
    expect(await screen.findByText('Business 1')).toBeTruthy();
  });
});
