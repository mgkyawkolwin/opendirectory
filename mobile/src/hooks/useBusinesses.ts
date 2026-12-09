import { InfiniteData, useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { bannerApi, businessApi, ListKind } from '@/api/endpoints';
import type {
  BusinessDetail,
  BusinessEngagement,
  BusinessListParams,
  BusinessSummary,
  PagedResult,
  Rating,
} from '@/api/types';

export const queryKeys = {
  list: (kind: ListKind, params: BusinessListParams) => ['businesses', kind, params] as const,
  detail: (id: string) => ['business', id] as const,
  ratings: (id: string) => ['ratings', id] as const,
};

/** Infinite (lazy-loaded) business listing. `screen` is reported to the API for page-activity logging. */
export function useBusinessList(kind: ListKind, params: BusinessListParams, screen: string, enabled = true) {
  const query = useInfiniteQuery({
    queryKey: queryKeys.list(kind, params),
    initialPageParam: 1,
    queryFn: ({ pageParam }) => businessApi.list(kind, params, pageParam, screen),
    getNextPageParam: (last: PagedResult<BusinessSummary>) => (last.hasMore ? last.page + 1 : undefined),
    enabled,
  });
  const items = query.data?.pages.flatMap((p) => p.items) ?? [];
  return { ...query, items };
}

export function useBusiness(id: string | undefined) {
  return useQuery({
    queryKey: queryKeys.detail(id ?? ''),
    queryFn: () => businessApi.get(id as string),
    enabled: !!id,
  });
}

export function useRatings(id: string | undefined) {
  const query = useInfiniteQuery({
    queryKey: queryKeys.ratings(id ?? ''),
    initialPageParam: 1,
    queryFn: ({ pageParam }) => businessApi.ratings(id as string, pageParam),
    getNextPageParam: (last: PagedResult<Rating>) => (last.hasMore ? last.page + 1 : undefined),
    enabled: !!id,
  });
  const items = query.data?.pages.flatMap((p) => p.items) ?? [];
  return { ...query, items };
}

type ListCache = InfiniteData<PagedResult<BusinessSummary>>;

/** Applies a fresh engagement snapshot to the cached detail and every cached listing row. */
function useApplyEngagement() {
  const queryClient = useQueryClient();
  return (id: string, e: BusinessEngagement) => {
    queryClient.setQueryData<BusinessDetail>(queryKeys.detail(id), (old) => (old ? { ...old, ...e } : old));
    queryClient.setQueriesData<ListCache>({ queryKey: ['businesses'] }, (old) =>
      old
        ? {
            ...old,
            pages: old.pages.map((p) => ({
              ...p,
              items: p.items.map((b) =>
                b.id === id
                  ? { ...b, likeCount: e.likeCount, ratingAvg: e.ratingAvg, ratingCount: e.ratingCount, isLiked: e.isLiked, isFavorite: e.isFavorite }
                  : b,
              ),
            })),
          }
        : old,
    );
  };
}

export function useToggleLike(id: string) {
  const apply = useApplyEngagement();
  return useMutation({ mutationFn: (on: boolean) => businessApi.like(id, on), onSuccess: (e) => apply(id, e) });
}

export function useToggleFavorite(id: string) {
  const apply = useApplyEngagement();
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (on: boolean) => businessApi.favorite(id, on),
    onSuccess: (e) => {
      apply(id, e);
      // The favorites list changes membership, so it needs a refetch rather than an in-place patch.
      void queryClient.invalidateQueries({ queryKey: ['businesses', 'favorites'] });
    },
  });
}

export function useRateBusiness(id: string) {
  const apply = useApplyEngagement();
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: { rating: number; comment?: string | null } | null) =>
      body ? businessApi.rate(id, body) : businessApi.removeRating(id),
    onSuccess: (e) => {
      apply(id, e);
      void queryClient.invalidateQueries({ queryKey: queryKeys.ratings(id) });
    },
  });
}

/** Active banners for the current user. */
export function useActiveBanners() {
  return useInfiniteQuery({
    queryKey: ['banners', 'active'],
    initialPageParam: 1,
    queryFn: ({ pageParam }) => bannerApi.list('active', pageParam),
    getNextPageParam: (last: PagedResult) => (last.hasMore ? last.page + 1 : undefined),
  });
}

export function useBanners() {
  return useQuery({
    queryKey: ['banners'],
    queryFn: bannerApi.list,
  });
}
