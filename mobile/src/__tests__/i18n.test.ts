import en from '@/i18n/en';
import my from '@/i18n/my';

const flatten = (obj: Record<string, unknown>, prefix = ''): string[] =>
  Object.entries(obj).flatMap(([key, value]) =>
    typeof value === 'object' && value !== null
      ? flatten(value as Record<string, unknown>, `${prefix}${key}.`)
      : [`${prefix}${key}`],
  );

const placeholders = (text: string) => (text.match(/{{\s*\w+\s*}}/g) ?? []).sort().join(',');

const get = (obj: Record<string, unknown>, path: string): string =>
  path.split('.').reduce<unknown>((acc, part) => (acc as Record<string, unknown>)[part], obj) as string;

describe('translations', () => {
  const enKeys = flatten(en);
  const myKeys = flatten(my);

  it('Myanmar has exactly the same keys as English', () => {
    expect(myKeys.sort()).toEqual(enKeys.sort());
  });

  it('has no empty strings', () => {
    for (const key of enKeys) {
      expect(get(en, key).trim()).not.toBe('');
      expect(get(my, key).trim()).not.toBe('');
    }
  });

  it('keeps interpolation placeholders consistent', () => {
    for (const key of enKeys) {
      expect(placeholders(get(my, key))).toBe(placeholders(get(en, key)));
    }
  });

  it('localizes every API error code', () => {
    const codes = [
      'EMAIL_TAKEN', 'INVALID_CREDENTIALS', 'INVALID_REFRESH_TOKEN', 'USER_DISABLED', 'SOCIAL_TOKEN_INVALID',
      'BUSINESS_NOT_FOUND', 'NOT_OWNER', 'CANNOT_RATE_OWN_BUSINESS', 'CONCURRENCY_CONFLICT', 'VALIDATION_FAILED',
    ];
    for (const code of codes) {
      expect(en.errors).toHaveProperty(code);
      expect(my.errors).toHaveProperty(code);
    }
  });
});
