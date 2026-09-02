const apiBaseUrl = import.meta.env.VITE_API_BASE_URL?.trim().replace(/\/+$/, '') ?? '';
const defaultTimeoutMilliseconds = 30_000;

export const unauthorizedSessionEvent = 'SALON:pos-unauthorized-session';
export const forbiddenSessionEvent = 'SALON:pos-forbidden-session';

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

function isLegacyCustomerSearchPath(path: string): boolean {
  return path.startsWith('/api/customers/?');
}

function posScopedPath(path: string): string {
  // Legacy checkout calls ko centrally POS-scoped read endpoints par route karte hain.
  // Isse cashier ko customers/employees/appointments ki Admin permissions ki zarurat nahi padti.
  if (isLegacyCustomerSearchPath(path)) {
    const query = new URLSearchParams(path.split('?')[1] ?? '');
    const search = query.get('search');
    const pageSize = Number(query.get('pageSize'));
    const limit = Number.isFinite(pageSize) && pageSize > 0 ? Math.min(Math.floor(pageSize), 30) : 10;
    return search
      ? `/api/pos/customers?search=${encodeURIComponent(search)}&limit=${limit}`
      : path;
  }

  if (path.startsWith('/api/employees/?')) {
    const query = new URLSearchParams(path.split('?')[1] ?? '');
    const branchId = query.get('branchId');
    return branchId
      ? `/api/pos/employees?branchId=${encodeURIComponent(branchId)}`
      : path;
  }

  if (path.startsWith('/api/appointments/?')) {
    const query = new URLSearchParams(path.split('?')[1] ?? '');
    const branchId = query.get('branchId');
    const date = query.get('from');
    return branchId && date
      ? `/api/pos/appointments?branchId=${encodeURIComponent(branchId)}&date=${encodeURIComponent(date)}`
      : path;
  }

  const appointmentDetail = path.match(/^\/api\/appointments\/(\d+)$/);
  if (appointmentDetail) {
    return `/api/pos/appointments/${appointmentDetail[1]}`;
  }

  return path;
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
    response = await fetch(`${apiBaseUrl}${posScopedPath(path)}`, {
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
      'Confirm that the backend API is running and the HTTPS development certificate is trusted.',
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
      // Database entity IDs remain numbers in the POS. Technical identifiers
      // such as installationId/provider references are intentionally untouched.
      payload = JSON.parse(responseText) as unknown;
    } catch {
      payload = null;
    }
  }

  if (!response.ok) {
    if (response.status === 401 && accessToken) {
      window.dispatchEvent(new Event(unauthorizedSessionEvent));
    }
    if (response.status === 403 && accessToken) {
      window.dispatchEvent(new Event(forbiddenSessionEvent));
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

  if (isLegacyCustomerSearchPath(path) && Array.isArray(payload)) {
    // Checkout abhi Admin-style paged contract consume karta hai; POS-safe result ko wahi shape dete hain.
    return {
      items: payload,
      page: 1,
      pageSize: payload.length,
      totalCount: payload.length,
      totalPages: payload.length === 0 ? 0 : 1,
    } as unknown as T;
  }

  return payload as T;
}
