import { useMutation, useQueryClient } from '@tanstack/react-query';
import { supportApi } from '@/api/endpoints';
import type { SupportBody } from '@/api/endpoints';
import { notificationKeys } from '@/hooks/useNotifications';

/** Sends a contact-form message. The server adds an in-app notification for the user, so the bell is refreshed. */
export function useSubmitSupport() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: SupportBody) => supportApi.submit(body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: notificationKeys.list });
      void queryClient.invalidateQueries({ queryKey: notificationKeys.unread });
    },
  });
}
