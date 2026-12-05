import { Alert, AlertButton, Platform } from 'react-native';

/**
 * Cross-platform replacement for `Alert.alert`. React Native's Alert does nothing on web, so there
 * the browser's own alert / confirm dialogs are used: with several buttons the first non-cancel
 * button is the "OK" action and the cancel button (if any) is the "Cancel" action.
 */
export function alert(title: string, message?: string, buttons?: AlertButton[]): void {
  if (Platform.OS !== 'web') {
    Alert.alert(title, message, buttons);
    return;
  }

  const text = message ? `${title}\n\n${message}` : title;
  if (!buttons || buttons.length <= 1) {
    globalThis.alert(text);
    buttons?.[0]?.onPress?.();
    return;
  }

  const cancel = buttons.find((b) => b.style === 'cancel');
  const confirmed = buttons.find((b) => b !== cancel);
  if (globalThis.confirm(text)) confirmed?.onPress?.();
  else cancel?.onPress?.();
}
