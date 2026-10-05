import { apiBaseUrl } from '../api/apiBaseUrl';

export function mediaUrl(value: string | null | undefined): string | null {
  const path = value?.trim();
  if (!path || !apiBaseUrl) return null;
  try {
    const url = new URL(path, `${apiBaseUrl}/`);
    return url.protocol === 'https:' || url.protocol === 'http:' ? url.toString() : null;
  } catch {
    return null;
  }
}
