import i18n from '@/i18n';
import { mediaApi, PickedFile } from '@/api/endpoints';
import type { MediaKind, UploadedMedia } from '@/api/types';
import { errorMessage } from './errors';

/** The API rejects uploads above this size. */
export const MAX_UPLOAD_BYTES = 5 * 1024 * 1024;

export interface UploadOutcome {
  uploaded: UploadedMedia[];
  /** Localized message for the first file that failed (later files are not attempted). */
  error?: string;
}

/** Uploads the files one after another, returning what succeeded and the first error, if any. */
export async function uploadFiles(kind: MediaKind, files: PickedFile[]): Promise<UploadOutcome> {
  const uploaded: UploadedMedia[] = [];
  for (const file of files) {
    if (file.size && file.size > MAX_UPLOAD_BYTES) return { uploaded, error: i18n.t('upload.tooLarge', { name: file.name }) };
    try {
      uploaded.push(await mediaApi.upload(kind, file));
    } catch (e) {
      return { uploaded, error: errorMessage(e) };
    }
  }
  return { uploaded };
}
