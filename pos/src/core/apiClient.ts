const apiBaseUrl = import.meta.env.VITE_API_BASE_URL?.trim().replace(/\/+$/, '') ?? '';
const defaultTimeoutMilliseconds = 30_000;

export const unauthorizedSessionEvent = 'kaifac:pos-unauthorized-session';

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly title: string,
    message: string,
    public readonly fieldErrors: Record<string, string[]> = {},
  ) {
    super(message);
    this.name = 'ApiError';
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

  const headers = new Headers(init.headers);
  if (!headers.has('Accept')) {
    headers.set('Accept', 'application/json, application/problem+json');
  }
  if (typeof init.body === 'string' && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }
  if (accessToken) {
    headers.set('Authorization', `Bearer ${accessToken}`);
  }

  const controller = new AbortController();
  const suppliedSignal = init.signal;
  const abortFromCaller = () => controller.abort(suppliedSignal?.reason);
  if (suppliedSignal?.aborted) abortFromCaller();
  else suppliedSignal?.addEventListener('abort', abortFromCaller, { once: true });

  const timeoutId = window.setTimeout(
    () => controller.abort(new DOMException('Request timed out.', 'TimeoutError')),
    defaultTimeoutMilliseconds,
  );

  let response: Response;
  try {
    response = await fetch(`${apiBaseUrl}${path}`, {
      ...init,
      signal: controller.signal,
      headers,
      cache: 'no-store',
    });
  } catch {
    if (suppliedSignal?.aborted) {
      throw new ApiError(0, 'Request cancelled', 'The request was cancelled.');
    }
    if (controller.signal.aborted) {
      throw new ApiError(0, 'Request timed out', 'The server did not respond in time.');
    }
    throw new ApiError(
      0,
      'Cannot connect to the server',
      'Confirm that the backend API is running and the HTTPS certificate is trusted.',
    );
  } finally {
    window.clearTimeout(timeoutId);
    suppliedSignal?.removeEventListener('abort', abortFromCaller);
  }

  if (response.status === 204) return undefined as T;

  const responseText = await response.text().catch(() => '');
  const contentType = response.headers.get('content-type')?.toLowerCase() ?? '';
  let payload: unknown = responseText;
  if (contentType.includes('json') && responseText.trim().length > 0) {
    try {
      payload = JSON.parse(responseText) as unknown;
    } catch {
      payload = null;
    }
  }

  if (!response.ok) {
    if (response.status === 401 && accessToken) {
      window.dispatchEvent(new Event(unauthorizedSessionEvent));
    }

    let title = 'Request failed';
    let detail = `The server returned ${response.status}.`;
    let fieldErrors: Record<string, string[]> = {};

    if (payload && typeof payload === 'object') {
      const body = payload as {
        title?: string;
        detail?: string;
        errors?: Record<string, string[]>;
      };
      title = body.title ?? title;
      detail = body.detail ?? detail;
      fieldErrors = body.errors ?? fieldErrors;
    }

    throw new ApiError(response.status, title, detail, fieldErrors);
  }

  if (responseText.trim().length === 0) return undefined as T;
  return payload as T;
}
