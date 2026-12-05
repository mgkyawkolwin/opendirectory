import React from 'react';
import { Pressable, StyleSheet, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useTheme } from '@/theme';

interface Props {
  value: number;
  onChange?: (value: number) => void;
  size?: number;
}

/** Five-star display. Becomes an input when `onChange` is provided. */
export function RatingStars({ value, onChange, size = 16 }: Props) {
  const { colors } = useTheme();
  const rounded = Math.round(value);

  return (
    <View style={styles.row} accessibilityLabel={`${value.toFixed(1)} / 5`}>
      {[1, 2, 3, 4, 5].map((n) => {
        const filled = n <= rounded;
        const icon = <Ionicons name={filled ? 'star' : 'star-outline'} size={size} color={filled ? colors.star : colors.placeholder} />;
        return onChange ? (
          <Pressable
            key={n}
            testID={`star-${n}`}
            accessibilityRole="button"
            accessibilityLabel={`${n}`}
            hitSlop={6}
            onPress={() => onChange(n)}
            style={styles.star}
          >
            {icon}
          </Pressable>
        ) : (
          <View key={n} style={styles.star}>
            {icon}
          </View>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center' },
  star: { marginRight: 2 },
});
