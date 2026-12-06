import { useToasts } from '@/store/toast';
import type { DialogButton } from '@/store/toast';
import { toast } from './toast';

/**
 * In-app replacement for the native / browser alert (those are never used).
 * - With two or more buttons it opens a confirmation dialog; the button with style "cancel" dismisses it.
 * - Otherwise it shows a toast (use `toast.success` / `toast.error` directly when the tone matters).
 */
export function alert(title: string, message?: string, buttons?: DialogButton[]): void {
  if (buttons && buttons.length > 1) {
    useToasts.getState().openDialog({ title, message, buttons });
    return;
  }

  toast.info(message ?? title, { title: message ? title : undefined });
  void buttons?.[0]?.onPress?.();
}
