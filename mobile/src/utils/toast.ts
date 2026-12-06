import { ToastAction, ToastTone, useToasts } from '@/store/toast';

interface ToastOptions {
  title?: string;
  action?: ToastAction;
}

const show = (tone: ToastTone, message: string, options?: ToastOptions) =>
  useToasts.getState().show({ tone, message, title: options?.title, action: options?.action });

/** Non-blocking messages shown at the top of the screen. */
export const toast = {
  success: (message: string, options?: ToastOptions) => show('success', message, options),
  error: (message: string, options?: ToastOptions) => show('error', message, options),
  info: (message: string, options?: ToastOptions) => show('info', message, options),
};
