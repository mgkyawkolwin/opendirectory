import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { notificationApi } from '@/api/endpoints';
import type { AppNotification, PagedResult } from '@/api/types';
import { useAuth } from '@/store/auth';

/** How often new messages are looked for while the app is open. */
export const POLL_MS = 5_000;

export const notificationKeys = {
  list: ['notifications'] as const,
  unread: ['notifications', 'unread'] as const,
  detail: (id: string) => ['notification', id] as const,
};

/** The signed-in user's messages, newest first (lazy-loaded). */
export function useNotifications(enabled = true) {
  const query = useInfiniteQuery({
    queryKey: notificationKeys.list,
    initialPageParam: 1,
    queryFn: ({ pageParam }) => notificationApi.list(pageParam),
    getNextPageParam: (last: PagedResult<AppNotification>) => (last.hasMore ? last.page + 1 : undefined),
    enabled,
    // Always show the latest messages when the screen is opened, and pick up new ones while it stays open.
    staleTime: 0,
    refetchInterval: POLL_MS,
  });
  const items = query.data?.pages.flatMap((p) => p.items) ?? [];
  return { ...query, items };
}

/** Whether there are unread messages (drives the red dot on the bell). Polled every few seconds. */
export function useUnreadCount() {
  const signedIn = useAuth((s) => s.user !== null);
  const query = useQuery({
    queryKey: notificationKeys.unread,
    queryFn: () => notificationApi.unreadCount(),
    enabled: signedIn,
    staleTime: 0,
    refetchInterval: POLL_MS,
  });
  return signedIn ? (query.data?.count ?? 0) : 0;
}

export function useNotification(id: string | undefined) {
  return useQuery({
    queryKey: notificationKeys.detail(id ?? ''),
    queryFn: () => notificationApi.get(id as string),
    enabled: !!id,
    staleTime: 0,
  });
}

/** Marks a message as read and refreshes the list and the bell badge. */
export function useMarkRead() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => notificationApi.markRead(id),
    onSuccess: (notification) => {
      queryClient.setQueryData(notificationKeys.detail(notification.id), notification);
      void queryClient.invalidateQueries({ queryKey: notificationKeys.list });
    },
  });
}

export function useMarkAllRead() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: () => notificationApi.markAllRead(),
    onSuccess: () => void queryClient.invalidateQueries({ queryKey: notificationKeys.list }),
  });
}
