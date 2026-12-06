import { create } from 'zustand';

export type ToastTone = 'success' | 'error' | 'info';

export interface ToastAction {
  label: string;
  onPress: () => void;
}

export interface ToastItem {
  id: number;
  tone: ToastTone;
  message: string;
  title?: string;
  action?: ToastAction;
}

export interface DialogButton {
  text: string;
  style?: 'default' | 'cancel' | 'destructive';
  onPress?: () => void | Promise<void>;
}

export interface DialogState {
  title: string;
  message?: string;
  buttons: DialogButton[];
}

interface ToastState {
  toasts: ToastItem[];
  dialog: DialogState | null;
  show: (toast: Omit<ToastItem, 'id'>) => void;
  dismiss: (id: number) => void;
  openDialog: (dialog: DialogState) => void;
  closeDialog: () => void;
}

let nextId = 1;
const MAX_VISIBLE = 2;

/** State behind the in-app toasts and confirmation dialogs (rendered by `ToastHost`). */
export const useToasts = create<ToastState>((set) => ({
  toasts: [],
  dialog: null,
  show: (toast) => set((s) => ({ toasts: [...s.toasts, { ...toast, id: nextId++ }].slice(-MAX_VISIBLE) })),
  dismiss: (id) => set((s) => ({ toasts: s.toasts.filter((t) => t.id !== id) })),
  openDialog: (dialog) => set({ dialog }),
  closeDialog: () => set({ dialog: null }),
}));
