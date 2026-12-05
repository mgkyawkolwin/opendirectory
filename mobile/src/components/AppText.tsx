import React from 'react';
import { Text, TextProps, StyleSheet } from 'react-native';
import { fontSize, useTheme } from '@/theme';
import { usePreferences } from '@/store/preferences';

type Variant = 'title' | 'heading' | 'body' | 'caption' | 'label';
type Tone = 'text' | 'secondary' | 'primary' | 'danger' | 'success' | 'onPrimary';

interface Props extends TextProps {
  variant?: Variant;
  tone?: Tone;
  bold?: boolean;
}

const sizes: Record<Variant, number> = {
  title: fontSize.xxl,
  heading: fontSize.lg,
  body: fontSize.md,
  caption: fontSize.xs,
  label: fontSize.sm,
};

export function AppText({ variant = 'body', tone = 'text', bold, style, children, ...rest }: Props) {
  const { colors } = useTheme();
  const language = usePreferences((s) => s.language);

  const color = {
    text: colors.text,
    secondary: colors.textSecondary,
    primary: colors.primary,
    danger: colors.danger,
    success: colors.success,
    onPrimary: colors.primaryText,
  }[tone];

  const size = sizes[variant];
  // Myanmar script has tall stacked glyphs: give it more vertical room so lines never clip.
  const lineHeight = Math.round(size * (language === 'my' ? 1.7 : 1.4));
  const weight = bold || variant === 'title' || variant === 'heading' ? '700' : variant === 'label' ? '600' : '400';

  return (
    <Text {...rest} style={[styles.base, { color, fontSize: size, lineHeight, fontWeight: weight }, style]}>
      {children}
    </Text>
  );
}

const styles = StyleSheet.create({ base: { includeFontPadding: true } });
