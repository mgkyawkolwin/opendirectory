/** Small, dependency-free validators shared by the forms (mirror the API-side rules). */
export const isEmail = (value: string): boolean => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value.trim());

export const isUsername = (value: string): boolean => /^[A-Za-z0-9._-]{3,30}$/.test(value.trim());

export const isStrongPassword = (value: string): boolean =>
  value.length >= 8 && value.length <= 100 && /[A-Za-z]/.test(value) && /[0-9]/.test(value);

export const isHttpUrl = (value: string): boolean => {
  try {
    const url = new URL(value.trim());
    return url.protocol === 'http:' || url.protocol === 'https:';
  } catch {
    return false;
  }
};

/** Parses a decimal number within [min, max]; returns null when empty and NaN when invalid. */
export function parseCoordinate(value: string, min: number, max: number): number | null {
  const trimmed = value.trim();
  if (!trimmed) return null;
  const n = Number(trimmed);
  return Number.isFinite(n) && n >= min && n <= max ? n : Number.NaN;
}

export const blankToNull = (value: string): string | null => {
  const trimmed = value.trim();
  return trimmed ? trimmed : null;
};
