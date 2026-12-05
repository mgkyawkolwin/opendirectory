import React from 'react';
import { Text } from 'react-native';
import { act, fireEvent, render, screen } from '@testing-library/react-native';
import '@/i18n';
import { PagedList, PagedQuery } from '@/components/PagedList';
import { RatingStars } from '@/components/RatingStars';
import { SelectField, SelectSheet } from '@/components/SelectSheet';
import { BusinessCard } from '@/components/BusinessCard';
import { ApiError } from '@/api/errors';
import type { BusinessSummary } from '@/api/types';

const options = [
  { value: '', label: 'All countries' },
  { value: 'MM', label: 'Myanmar' },
  { value: 'TH', label: 'Thailand' },
];

describe('SelectSheet', () => {
  it('renders options in a bottom sheet and reports the selection', async () => {
    const onSelect = jest.fn();
    const onClose = jest.fn();
    await render(<SelectSheet visible title="Country" options={options} value="MM" onSelect={onSelect} onClose={onClose} />);

    expect(screen.getByText('Country')).toBeTruthy();
    expect(screen.getByText('Thailand')).toBeTruthy();

    await fireEvent.press(screen.getByTestId('option-TH'));

    expect(onSelect).toHaveBeenCalledWith('TH');
    expect(onClose).toHaveBeenCalled();
  });

  it('filters options when searchable', async () => {
    await render(<SelectSheet visible searchable title="Country" options={options} value="" onSelect={jest.fn()} onClose={jest.fn()} />);

    await fireEvent.changeText(screen.getByTestId('sheet-search'), 'thai');

    expect(screen.getByText('Thailand')).toBeTruthy();
    expect(screen.queryByText('Myanmar')).toBeNull();
  });

  it('closes when the backdrop is pressed', async () => {
    const onClose = jest.fn();
    await render(<SelectSheet visible title="Country" options={options} value="" onSelect={jest.fn()} onClose={onClose} />);
    await fireEvent.press(screen.getByTestId('sheet-backdrop'));
    expect(onClose).toHaveBeenCalled();
  });
});

describe('SelectField', () => {
  it('shows the placeholder, opens the sheet on press and shows the chosen label', async () => {
    function Harness() {
      const [value, setValue] = React.useState('');
      return <SelectField testID="field" title="Country" placeholder="Pick one" options={options} value={value} onChange={setValue} />;
    }
    await render(<Harness />);

    expect(screen.getByText('All countries')).toBeTruthy(); // '' value maps to the "all" option label
    expect(screen.queryByTestId('select-sheet')).toBeNull();

    await fireEvent.press(screen.getByTestId('field'));
    expect(screen.getByTestId('select-sheet')).toBeTruthy();

    await fireEvent.press(screen.getByTestId('option-MM'));
    expect(screen.getAllByText('Myanmar').length).toBeGreaterThan(0);
  });
});

describe('RatingStars', () => {
  it('reports the tapped star when interactive', async () => {
    const onChange = jest.fn();
    await render(<RatingStars value={2} onChange={onChange} />);
    await fireEvent.press(screen.getByTestId('star-4'));
    expect(onChange).toHaveBeenCalledWith(4);
  });

  it('is read-only without onChange', async () => {
    await render(<RatingStars value={3.6} />);
    expect(screen.queryByTestId('star-1')).toBeNull();
  });
});

const business: BusinessSummary = {
  id: 'b1', name: 'Golden Valley', categoryId: 'c1', categoryNameEn: 'Restaurants', categoryNameMy: 'စားသောက်ဆိုင်',
  city: 'Yangon', countryCode: 'MM', bannerImageUrl: null, logoImageUrl: null, ratingAvg: 4.5, ratingCount: 2, likeCount: 1, status: 'Pending',
  isLiked: false, isFavorite: true,
};

describe('BusinessCard', () => {
  it('shows key facts, favorite marker and status when requested', async () => {
    const onPress = jest.fn();
    await render(<BusinessCard business={business} onPress={onPress} showStatus />);

    expect(screen.getByText('Golden Valley')).toBeTruthy();
    expect(screen.getByText('Restaurants')).toBeTruthy();
    expect(screen.getByText('Yangon, MM')).toBeTruthy();
    expect(screen.getByTestId('favorite-indicator')).toBeTruthy();
    expect(screen.getByText('Pending review')).toBeTruthy();

    await fireEvent.press(screen.getByTestId('business-b1'));
    expect(onPress).toHaveBeenCalled();
  });
});

function makeQuery(overrides: Partial<PagedQuery> = {}): PagedQuery {
  return {
    isLoading: false,
    isError: false,
    error: null,
    refetch: jest.fn().mockResolvedValue(undefined),
    hasNextPage: false,
    isFetchingNextPage: false,
    fetchNextPage: jest.fn().mockResolvedValue(undefined),
    ...overrides,
  };
}

const renderItem = ({ item }: { item: { id: string } }) => <Text>{`item-${item.id}`}</Text>;

describe('PagedList', () => {
  it('renders items', async () => {
    await render(<PagedList testID="list" data={[{ id: '1' }, { id: '2' }]} query={makeQuery()} keyExtractor={(i) => i.id} renderItem={renderItem} />);
    expect(screen.getByText('item-1')).toBeTruthy();
    expect(screen.getByText('item-2')).toBeTruthy();
  });

  it('supports pull-down-to-refresh', async () => {
    const query = makeQuery();
    await render(<PagedList testID="list" data={[{ id: '1' }]} query={query} keyExtractor={(i) => i.id} renderItem={renderItem} />);

    const list = screen.getByTestId('list');
    await act(async () => {
      await list.props.refreshControl.props.onRefresh();
    });

    expect(query.refetch).toHaveBeenCalledTimes(1);
  });

  it('lazy-loads the next page near the end of the list', async () => {
    const query = makeQuery({ hasNextPage: true });
    await render(<PagedList testID="list" data={[{ id: '1' }]} query={query} keyExtractor={(i) => i.id} renderItem={renderItem} />);

    await fireEvent(screen.getByTestId('list'), 'endReached');

    expect(query.fetchNextPage).toHaveBeenCalledTimes(1);
  });

  it('does not fetch when there is no next page', async () => {
    const query = makeQuery({ hasNextPage: false });
    await render(<PagedList testID="list" data={[{ id: '1' }]} query={query} keyExtractor={(i) => i.id} renderItem={renderItem} />);

    await fireEvent(screen.getByTestId('list'), 'endReached');

    expect(query.fetchNextPage).not.toHaveBeenCalled();
  });

  it('does not fetch again while a page is loading and shows the footer spinner', async () => {
    const query = makeQuery({ hasNextPage: true, isFetchingNextPage: true });
    await render(<PagedList testID="list" data={[{ id: '1' }]} query={query} keyExtractor={(i) => i.id} renderItem={renderItem} />);

    await fireEvent(screen.getByTestId('list'), 'endReached');

    expect(query.fetchNextPage).not.toHaveBeenCalled();
    expect(screen.getByTestId('loading-more')).toBeTruthy();
  });

  it('shows loading, empty and error states', async () => {
    const view = await render(<PagedList data={[]} query={makeQuery({ isLoading: true })} keyExtractor={(i: { id: string }) => i.id} renderItem={renderItem} />);
    expect(screen.getByTestId('loading')).toBeTruthy();

    await view.rerender(<PagedList data={[]} query={makeQuery()} keyExtractor={(i: { id: string }) => i.id} renderItem={renderItem} emptyTitle="Nothing here" />);
    expect(screen.getByText('Nothing here')).toBeTruthy();

    const refetch = jest.fn().mockResolvedValue(undefined);
    await view.rerender(
      <PagedList
        data={[]}
        query={makeQuery({ isError: true, error: new ApiError(0, 'NETWORK_ERROR', 'x'), refetch })}
        keyExtractor={(i: { id: string }) => i.id}
        renderItem={renderItem}
      />,
    );
    expect(screen.getByTestId('error-state')).toBeTruthy();
    expect(screen.getByText(/Cannot reach the server/)).toBeTruthy();
    await fireEvent.press(screen.getByText('Try again'));
    expect(refetch).toHaveBeenCalled();
  });
});
