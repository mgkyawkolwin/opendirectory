import i18n from '@/i18n';
import { ApiError } from '@/api/errors';

/** Translates an unknown error into a localized message using the API's stable error codes. */
export function errorMessage(error: unknown): string {
  const code = error instanceof ApiError ? error.code : 'UNKNOWN';
  const key = `errors.${code}`;
  if (i18n.exists(key)) return i18n.t(key);
  if (error instanceof ApiError && error.status >= 500) return i18n.t('errors.INTERNAL_ERROR');
  return i18n.t('errors.UNKNOWN');
}

/** First field-level validation message for a given (camelCase) field, if any. */
export function fieldError(error: unknown, field: string): string | undefined {
  if (error instanceof ApiError) return error.fieldErrors[field]?.[0];
  return undefined;
}
