import * as DocumentPicker from 'expo-document-picker';
import * as ImagePicker from 'expo-image-picker';
import type { PickedFile } from '@/api/endpoints';

const extensionFor = (mimeType?: string | null): string => {
  switch (mimeType) {
    case 'image/png':
      return 'png';
    case 'image/webp':
      return 'webp';
    case 'image/gif':
      return 'gif';
    case 'application/pdf':
      return 'pdf';
    default:
      return 'jpg';
  }
};

const mimeFromName = (name: string): string => {
  const ext = name.split('.').pop()?.toLowerCase();
  if (ext === 'pdf') return 'application/pdf';
  if (ext === 'png') return 'image/png';
  if (ext === 'webp') return 'image/webp';
  if (ext === 'gif') return 'image/gif';
  return 'image/jpeg';
};

/** Opens the photo library. Resolves to an empty list when the user cancels. */
export async function pickImages(multiple = false): Promise<PickedFile[]> {
  const result = await ImagePicker.launchImageLibraryAsync({
    mediaTypes: ['images'],
    allowsMultipleSelection: multiple,
    quality: 0.8,
  });
  if (result.canceled) return [];

  return result.assets.map((asset, index) => ({
    uri: asset.uri,
    name: asset.fileName ?? `image-${Date.now()}-${index}.${extensionFor(asset.mimeType)}`,
    mimeType: asset.mimeType ?? 'image/jpeg',
    file: asset.file as Blob | undefined,
    size: asset.fileSize,
  }));
}

/** Opens the system file picker for registration documents (images or PDF). */
export async function pickDocuments(multiple = true): Promise<PickedFile[]> {
  const result = await DocumentPicker.getDocumentAsync({
    type: ['image/*', 'application/pdf'],
    multiple,
    copyToCacheDirectory: true,
  });
  if (result.canceled) return [];

  return result.assets.map((asset) => ({
    uri: asset.uri,
    name: asset.name,
    mimeType: asset.mimeType ?? mimeFromName(asset.name),
    file: asset.file as Blob | undefined,
    size: asset.size,
  }));
}
