import { ApiError, apiBaseUrl } from '../core/apiClient';

export type ImagePurpose =
  | 'employee'
  | 'customer'
  | 'product'
  | 'service'
  | 'package'
  | 'membership'
  | 'salon'
  | 'branch'
  | 'expense'
  | 'inventory'
  | 'appointment'
  | 'user'
  | 'loyalty'
  | 'notification';
export interface UploadedImage {
  path: string;
  url: string;
  fileName: string;
  length: number;
  contentType: string;
}

export async function uploadImage(
  token: string,
  file: File,
  purpose: ImagePurpose,
): Promise<UploadedImage> {
  const body = new FormData();
  body.append('file', file);
  const response = await fetch(
    `${apiBaseUrl}/api/media/images?purpose=${encodeURIComponent(purpose)}`,
    {
      method: 'POST',
      headers: { Authorization: `Bearer ${token}` },
      body,
    },
  );
  if (!response.ok) {
    const problem = (await response.json().catch(() => null)) as {
      title?: string;
      detail?: string;
      errors?: Record<string, string[]>;
    } | null;
    const fieldMessage = Object.values(problem?.errors ?? {}).flat().find(Boolean);
    throw new ApiError(
      response.status,
      problem?.title || 'Image upload failed',
      problem?.detail || fieldMessage,
      problem?.errors,
    );
  }
  return response.json() as Promise<UploadedImage>;
}

export function mediaUrl(path: string | null | undefined): string {
  if (!path) return '';
  return /^https?:\/\//i.test(path)
    ? path
    : `${apiBaseUrl}${path.startsWith('/') ? path : `/${path}`}`;
}
