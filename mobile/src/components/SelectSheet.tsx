import React, { useEffect, useMemo, useState } from 'react';
import {
  Animated,
  Easing,
  FlatList,
  Modal,
  Pressable,
  StyleSheet,
  TextInput,
  useWindowDimensions,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { fontSize, radius, spacing, useTheme } from '@/theme';
import { AppText } from './AppText';

export interface SelectOption {
  value: string;
  label: string;
}

interface SheetProps {
  visible: boolean;
  title: string;
  options: SelectOption[];
  value: string | undefined;
  onSelect: (value: string) => void;
  onClose: () => void;
  searchable?: boolean;
  searchPlaceholder?: string;
}

/**
 * Bottom sheet that slides up from the screen edge. All drop-down style selections in the app use
 * this component instead of centered dialogs or popups.
 */
export function SelectSheet({
  visible,
  title,
  options,
  value,
  onSelect,
  onClose,
  searchable,
  searchPlaceholder,
}: SheetProps) {
  const { colors } = useTheme();
  const insets = useSafeAreaInsets();
  const { height } = useWindowDimensions();
  const [translateY] = useState(() => new Animated.Value(height));
  const [fade] = useState(() => new Animated.Value(0));
  const [mounted, setMounted] = useState(visible);
  const [query, setQuery] = useState('');

  // Mount the modal as soon as it is requested; it is unmounted after the slide-out animation ends.
  if (visible && !mounted) setMounted(true);

  useEffect(() => {
    if (visible) {
      Animated.parallel([
        Animated.timing(translateY, { toValue: 0, duration: 260, easing: Easing.out(Easing.cubic), useNativeDriver: true }),
        Animated.timing(fade, { toValue: 1, duration: 260, useNativeDriver: true }),
      ]).start();
    } else {
      Animated.parallel([
        Animated.timing(translateY, { toValue: height, duration: 200, easing: Easing.in(Easing.cubic), useNativeDriver: true }),
        Animated.timing(fade, { toValue: 0, duration: 200, useNativeDriver: true }),
      ]).start(({ finished }) => {
        if (finished) setMounted(false);
      });
    }
  }, [visible, height, translateY, fade]);

  const close = () => {
    setQuery('');
    onClose();
  };

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    return q ? options.filter((o) => o.label.toLowerCase().includes(q)) : options;
  }, [options, query]);

  return (
    <Modal transparent visible={mounted} animationType="none" onRequestClose={close} statusBarTranslucent>
      <View style={styles.root}>
        <Animated.View style={[StyleSheet.absoluteFill, { backgroundColor: colors.overlay, opacity: fade }]}>
          <Pressable style={StyleSheet.absoluteFill} onPress={close} accessibilityLabel="close" testID="sheet-backdrop" />
        </Animated.View>

        <Animated.View
          testID="select-sheet"
          style={[
            styles.sheet,
            {
              backgroundColor: colors.surface,
              maxHeight: height * 0.75,
              paddingBottom: Math.max(insets.bottom, spacing.lg),
              transform: [{ translateY }],
            },
          ]}
        >
          <View style={[styles.handle, { backgroundColor: colors.border }]} />
          <AppText variant="heading" style={styles.title}>
            {title}
          </AppText>

          {searchable ? (
            <View style={[styles.search, { borderColor: colors.border, backgroundColor: colors.background }]}>
              <Ionicons name="search" size={18} color={colors.placeholder} />
              <TextInput
                value={query}
                onChangeText={setQuery}
                placeholder={searchPlaceholder}
                placeholderTextColor={colors.placeholder}
                style={[styles.searchInput, { color: colors.text }]}
                autoCorrect={false}
                testID="sheet-search"
              />
            </View>
          ) : null}

          <FlatList
            data={filtered}
            keyExtractor={(o) => o.value || '__all__'}
            keyboardShouldPersistTaps="handled"
            renderItem={({ item }) => {
              const selected = item.value === (value ?? '');
              return (
                <Pressable
                  testID={`option-${item.value || 'all'}`}
                  accessibilityRole="button"
                  accessibilityState={{ selected }}
                  onPress={() => {
                    onSelect(item.value);
                    close();
                  }}
                  style={({ pressed }) => [styles.option, pressed && { backgroundColor: colors.surfaceAlt }]}
                >
                  <AppText style={styles.optionLabel} bold={selected} tone={selected ? 'primary' : 'text'}>
                    {item.label}
                  </AppText>
                  {selected ? <Ionicons name="checkmark" size={20} color={colors.primary} /> : null}
                </Pressable>
              );
            }}
          />
        </Animated.View>
      </View>
    </Modal>
  );
}

interface FieldProps {
  label?: string;
  title: string;
  placeholder: string;
  options: SelectOption[];
  value: string | undefined;
  onChange: (value: string) => void;
  error?: string;
  searchable?: boolean;
  searchPlaceholder?: string;
  testID?: string;
  compact?: boolean;
}

/** Form field that shows the current selection and opens a {@link SelectSheet} when pressed. */
export function SelectField({
  label,
  title,
  placeholder,
  options,
  value,
  onChange,
  error,
  searchable,
  searchPlaceholder,
  testID,
  compact,
}: FieldProps) {
  const { colors } = useTheme();
  const [open, setOpen] = useState(false);
  const selected = options.find((o) => o.value === (value ?? ''));

  return (
    <View style={compact ? styles.compact : styles.field}>
      {label ? (
        <AppText variant="label" tone="secondary" style={styles.label}>
          {label}
        </AppText>
      ) : null}
      <Pressable
        testID={testID}
        accessibilityRole="button"
        accessibilityLabel={label ?? title}
        onPress={() => setOpen(true)}
        style={[
          styles.control,
          { backgroundColor: colors.surface, borderColor: error ? colors.danger : colors.border },
        ]}
      >
        <AppText style={styles.controlText} numberOfLines={1} tone={selected ? 'text' : 'secondary'}>
          {selected ? selected.label : placeholder}
        </AppText>
        <Ionicons name="chevron-down" size={18} color={colors.textSecondary} />
      </Pressable>
      {error ? (
        <AppText variant="caption" tone="danger" style={styles.error}>
          {error}
        </AppText>
      ) : null}

      <SelectSheet
        visible={open}
        title={title}
        options={options}
        value={value}
        onSelect={onChange}
        onClose={() => setOpen(false)}
        searchable={searchable}
        searchPlaceholder={searchPlaceholder}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1, justifyContent: 'flex-end' },
  sheet: { borderTopLeftRadius: radius.lg, borderTopRightRadius: radius.lg, paddingTop: spacing.sm },
  handle: { alignSelf: 'center', width: 40, height: 4, borderRadius: 2, marginBottom: spacing.md },
  title: { paddingHorizontal: spacing.lg, paddingBottom: spacing.sm },
  search: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.sm,
    marginHorizontal: spacing.lg,
    marginBottom: spacing.sm,
    paddingHorizontal: spacing.md,
    borderWidth: 1,
    borderRadius: radius.md,
  },
  searchInput: { flex: 1, minHeight: 44, fontSize: fontSize.md },
  option: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    paddingHorizontal: spacing.lg,
    minHeight: 52,
  },
  optionLabel: { flex: 1, paddingRight: spacing.md },
  field: { marginBottom: spacing.lg },
  compact: { flex: 1 },
  label: { marginBottom: spacing.xs },
  control: {
    minHeight: 48,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: spacing.sm,
    borderWidth: 1,
    borderRadius: radius.md,
    paddingHorizontal: spacing.md,
  },
  controlText: { flex: 1 },
  error: { marginTop: spacing.xs },
});
