const apiBaseUrl = import.meta.env.VITE_API_BASE_URL?.trim().replace(/\/+$/, '') ?? '';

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
