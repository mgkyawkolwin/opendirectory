import { blankToNull, isEmail, isHttpUrl, isStrongPassword, parseCoordinate } from '@/utils/validation';

describe('validation', () => {
  it('validates emails', () => {
    expect(isEmail('a@b.co')).toBe(true);
    expect(isEmail(' a@b.co ')).toBe(true);
    expect(isEmail('nope')).toBe(false);
    expect(isEmail('a@b')).toBe(false);
  });

  it('requires 8+ chars with a letter and a digit', () => {
    expect(isStrongPassword('Passw0rd')).toBe(true);
    expect(isStrongPassword('short1')).toBe(false);
    expect(isStrongPassword('allletters')).toBe(false);
    expect(isStrongPassword('12345678')).toBe(false);
  });

  it('accepts only http(s) urls', () => {
    expect(isHttpUrl('https://example.com/x')).toBe(true);
    expect(isHttpUrl('http://example.com')).toBe(true);
    expect(isHttpUrl('ftp://example.com')).toBe(false);
    // eslint-disable-next-line no-script-url
    expect(isHttpUrl('javascript:alert(1)')).toBe(false);
    expect(isHttpUrl('example.com')).toBe(false);
  });

  it('parses coordinates', () => {
    expect(parseCoordinate('', -90, 90)).toBeNull();
    expect(parseCoordinate(' 16.8 ', -90, 90)).toBe(16.8);
    expect(parseCoordinate('91', -90, 90)).toBeNaN();
    expect(parseCoordinate('abc', -90, 90)).toBeNaN();
  });

  it('turns blank strings into null', () => {
    expect(blankToNull('  ')).toBeNull();
    expect(blankToNull(' x ')).toBe('x');
  });
});
