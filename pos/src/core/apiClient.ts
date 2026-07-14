const apiBaseUrl = import.meta.env.VITE_API_BASE_URL?.replace(/\/$/, '') ?? '';

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly title: string,
    message: string,
    public readonly fieldErrors: Record<string, string[]> = {},
  ) {
    super(message);
  }
}

export async function apiRequest<T>(
  path: string,
  init: RequestInit = {},
  accessToken?: string,
): Promise<T> {
  if (!apiBaseUrl) {
    throw new ApiError(0, 'Configuration error', 'VITE_API_BASE_URL is not configured.');
  }

  const response = await fetch(`${apiBaseUrl}${path}`, {
    ...init,
    headers: {
      Accept: 'application/json',
      ...(init.body ? { 'Content-Type': 'application/json' } : {}),
      ...(accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
      ...init.headers,
    },
  });

  if (response.ok) {
    if (response.status === 204) return undefined as T;
    return (await response.json()) as T;
  }

  let title = 'Request failed';
  let detail = `The server returned ${response.status}.`;
  let fieldErrors: Record<string, string[]> = {};

  try {
    const body = (await response.json()) as {
      title?: string;
      detail?: string;
      errors?: Record<string, string[]>;
    };
    title = body.title ?? title;
    detail = body.detail ?? detail;
    fieldErrors = body.errors ?? fieldErrors;
  } catch {
    // Preserve the HTTP status fallback when the response is not JSON.
  }

  throw new ApiError(response.status, title, detail, fieldErrors);
}
