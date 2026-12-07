import { Platform, Share } from 'react-native';
import { config } from '@/config';
import { toast } from './toast';

const MAX_SUMMARY_LENGTH = 200;

/**
 * Public share link for a business. It points at the API host, which serves a server-rendered page
 * with Open Graph tags so link previews work for crawlers that do not run JavaScript.
 */
export function businessShareUrl(id: string): string {
  const apiOrigin = config.apiUrl.replace(/\/api\/v1\/?$/, '');
  return `${apiOrigin}/share/businesses/${encodeURIComponent(id)}`;
}

/** Plain-text summary for meta descriptions: the description when present, otherwise the fallback. */
export function businessSummary(description: string | null | undefined, fallback: string): string {
  const text = (description?.trim() ? description : fallback).replace(/\s+/g, ' ').trim();
  return text.length <= MAX_SUMMARY_LENGTH ? text : `${text.slice(0, MAX_SUMMARY_LENGTH - 1).trimEnd()}…`;
}

interface ShareBusinessOptions {
  id: string;
  name: string;
  copiedMessage: string;
  failedMessage: string;
}

/**
 * Opens the native share sheet on mobile and the Web Share API on the web.
 * Browsers without Web Share fall back to copying the link to the clipboard.
 */
export async function shareBusiness({ id, name, copiedMessage, failedMessage }: ShareBusinessOptions): Promise<void> {
  const url = businessShareUrl(id);

  try {
    if (Platform.OS !== 'web') {
      await Share.share({ title: name, message: `${name}\n${url}` });
      return;
    }

    if (typeof navigator !== 'undefined' && typeof navigator.share === 'function') {
      await Share.share({ title: name, url });
      return;
    }

    await navigator.clipboard.writeText(url);
    toast.success(copiedMessage);
  } catch (e) {
    // Dismissing the share sheet rejects with AbortError on the web; that is not a failure.
    if (e instanceof Error && e.name === 'AbortError') return;
    toast.error(failedMessage);
  }
}
