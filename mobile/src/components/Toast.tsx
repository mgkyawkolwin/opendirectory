import React, { useEffect } from 'react';
import { Modal, Pressable, StyleSheet, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { DialogButton, ToastItem, useToasts } from '@/store/toast';
import { radius, spacing, useTheme } from '@/theme';
import { AppText } from './AppText';

const DURATION_MS = 4000;
const DURATION_WITH_ACTION_MS = 7000;

function Toast({ item }: { item: ToastItem }) {
  const { colors } = useTheme();
  const dismiss = useToasts((s) => s.dismiss);

  useEffect(() => {
    const handle = setTimeout(() => dismiss(item.id), item.action ? DURATION_WITH_ACTION_MS : DURATION_MS);
    return () => clearTimeout(handle);
  }, [item.id, item.action, dismiss]);

  const visual = {
    success: { icon: 'checkmark-circle' as const, tint: colors.success },
    error: { icon: 'alert-circle' as const, tint: colors.danger },
    info: { icon: 'information-circle' as const, tint: colors.primary },
  }[item.tone];

  return (
    <Pressable
      testID={`toast-${item.tone}`}
      accessibilityRole="alert"
      accessibilityLiveRegion="polite"
      onPress={() => dismiss(item.id)}
      style={[styles.toast, { backgroundColor: colors.surface, borderColor: colors.border, borderLeftColor: visual.tint, shadowColor: colors.shadow }]}
    >
      <Ionicons name={visual.icon} size={22} color={visual.tint} />
      <View style={styles.toastText}>
        {item.title ? <AppText variant="label">{item.title}</AppText> : null}
        <AppText variant={item.title ? 'caption' : 'body'} tone={item.title ? 'secondary' : 'text'}>
          {item.message}
        </AppText>
      </View>
      {item.action ? (
        <Pressable
          testID="toast-action"
          accessibilityRole="button"
          hitSlop={8}
          onPress={() => {
            dismiss(item.id);
            item.action?.onPress();
          }}
        >
          <AppText variant="label" tone="primary">
            {item.action.label}
          </AppText>
        </Pressable>
      ) : null}
    </Pressable>
  );
}

function ConfirmDialog() {
  const { colors } = useTheme();
  const dialog = useToasts((s) => s.dialog);
  const close = useToasts((s) => s.closeDialog);
  if (!dialog) return null;

  const dismissButton = dialog.buttons.find((b) => b.style === 'cancel');
  const choose = (button: DialogButton) => {
    close();
    void button.onPress?.();
  };

  return (
    <Modal transparent visible animationType="fade" onRequestClose={() => (dismissButton ? choose(dismissButton) : close())} statusBarTranslucent>
      <View style={[styles.backdrop, { backgroundColor: colors.overlay }]}>
        <View testID="confirm-dialog" style={[styles.dialog, { backgroundColor: colors.surface }]}>
          <AppText variant="heading">{dialog.title}</AppText>
          {dialog.message ? <AppText tone="secondary">{dialog.message}</AppText> : null}
          <View style={styles.dialogButtons}>
            {dialog.buttons.map((button) => (
              <Pressable
                key={button.text}
                testID={`dialog-${button.style ?? 'default'}-${button.text}`}
                accessibilityRole="button"
                onPress={() => choose(button)}
                style={({ pressed }) => [styles.dialogButton, pressed && { backgroundColor: colors.surfaceAlt }]}
              >
                <AppText
                  variant="label"
                  style={{ color: button.style === 'destructive' ? colors.danger : button.style === 'cancel' ? colors.textSecondary : colors.primary }}
                >
                  {button.text}
                </AppText>
              </Pressable>
            ))}
          </View>
        </View>
      </View>
    </Modal>
  );
}

/** Renders the toasts (top of the screen) and the confirmation dialog. Mount once at the app root. */
export function ToastHost() {
  const toasts = useToasts((s) => s.toasts);
  const insets = useSafeAreaInsets();

  return (
    <>
      <View pointerEvents="box-none" style={[styles.host, { top: insets.top + spacing.sm }]}>
        {toasts.map((item) => (
          <Toast key={item.id} item={item} />
        ))}
      </View>
      <ConfirmDialog />
    </>
  );
}

const styles = StyleSheet.create({
  host: { position: 'absolute', left: spacing.lg, right: spacing.lg, gap: spacing.sm, zIndex: 1000, alignItems: 'center' },
  toast: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.md,
    width: '100%',
    maxWidth: 520,
    padding: spacing.md,
    borderRadius: radius.md,
    borderWidth: StyleSheet.hairlineWidth,
    borderLeftWidth: 4,
    shadowOffset: { width: 0, height: 4 },
    shadowOpacity: 0.15,
    shadowRadius: 10,
    elevation: 6,
  },
  toastText: { flex: 1, gap: 2 },
  backdrop: { flex: 1, alignItems: 'center', justifyContent: 'center', padding: spacing.xl },
  dialog: { width: '100%', maxWidth: 420, borderRadius: radius.lg, padding: spacing.xl, gap: spacing.md },
  dialogButtons: { flexDirection: 'row', justifyContent: 'flex-end', gap: spacing.sm, marginTop: spacing.sm },
  dialogButton: { paddingHorizontal: spacing.lg, paddingVertical: spacing.sm, borderRadius: radius.md },
});
