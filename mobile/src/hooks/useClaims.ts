import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { claimApi } from '@/api/endpoints';
import type { Claim, PagedResult } from '@/api/types';

export const claimKeys = {
  list: ['claims'] as const,
  detail: (id: string) => ['claim', id] as const,
};

/** The signed-in user's claims, newest first (lazy-loaded). */
export function useClaims(enabled = true) {
  const query = useInfiniteQuery({
    queryKey: claimKeys.list,
    initialPageParam: 1,
    queryFn: ({ pageParam }) => claimApi.list(pageParam),
    getNextPageParam: (last: PagedResult<Claim>) => (last.hasMore ? last.page + 1 : undefined),
    enabled,
  });
  const items = query.data?.pages.flatMap((p) => p.items) ?? [];
  return { ...query, items };
}

export function useClaim(id: string | undefined) {
  return useQuery({
    queryKey: claimKeys.detail(id ?? ''),
    queryFn: () => claimApi.get(id as string),
    enabled: !!id,
    // Document links are short-lived signed URLs, so never reuse an old copy.
    staleTime: 0,
    gcTime: 0,
  });
}

/** Opens a claim on a business (or returns the user's existing open claim). */
export function useCreateClaim() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (businessId: string) => claimApi.create(businessId),
    onSuccess: (claim) => {
      queryClient.setQueryData(claimKeys.detail(claim.id), claim);
      void queryClient.invalidateQueries({ queryKey: claimKeys.list });
    },
  });
}

export function useUpdateClaim(id: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: { notes: string | null; documentUrls: string[]; rowVersion: number }) => claimApi.update(id, body),
    onSuccess: (claim) => {
      queryClient.setQueryData(claimKeys.detail(id), claim);
      void queryClient.invalidateQueries({ queryKey: claimKeys.list });
    },
  });
}
