import type { ProblemDetails } from './types';

const fallbackApiBaseUrl = 'https://localhost:7001';
const defaultTimeoutMilliseconds = 30_000;

export const unauthorizedSessionEvent = 'SALON:unauthorized-session';

const configuredApiBaseUrl = import.meta.env.VITE_API_BASE_URL?.trim() ?? '';

if (import.meta.env.PROD && configuredApiBaseUrl.length === 0) {
  throw new Error('VITE_API_BASE_URL must be configured for production builds.');
}

export const apiBaseUrl = (configuredApiBaseUrl || fallbackApiBaseUrl).replace(/\/+$/, '');

interface ApiRequestOptions extends RequestInit {
  token?: string;
  timeoutMilliseconds?: number;
}

export class ApiError extends Error {
  readonly status: number;
  readonly title: string;
  readonly fieldErrors: Record<string, string[]>;

  constructor(
    status: number,
    title: string,
    detail?: string,
    fieldErrors: Record<string, string[]> = {},
  ) {
    super(detail || title);
    this.name = 'ApiError';
    this.status = status;
    this.title = title;
    this.fieldErrors = fieldErrors;
  }
}

function getFirstFieldError(fieldErrors: Record<string, string[]>): string | undefined {
  for (const messages of Object.values(fieldErrors)) {
    const message = messages.find((value) => value.trim().length > 0);
    if (message) return message;
  }
  return undefined;
}

export async function apiRequest<T>(
  path: string,
  options: ApiRequestOptions = {},
): Promise<T> {
  const {
    token,
    headers: suppliedHeaders,
    timeoutMilliseconds = defaultTimeoutMilliseconds,
    signal: suppliedSignal,
    ...requestInit
  } = options;
  const headers = new Headers(suppliedHeaders);

  headers.set('Accept', 'application/json, application/problem+json');
  if (typeof requestInit.body === 'string' && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }

  if (token) {
    headers.set('Authorization', `Bearer ${token}`);
  }

  const controller = new AbortController();
  const abortFromCaller = () => controller.abort(suppliedSignal?.reason);
  if (suppliedSignal?.aborted) abortFromCaller();
  else suppliedSignal?.addEventListener('abort', abortFromCaller, { once: true });

  const timeoutId = window.setTimeout(
    () => controller.abort(new DOMException('Request timed out.', 'TimeoutError')),
    Math.max(1, timeoutMilliseconds),
  );

  let response: Response;
  try {
    response = await fetch(`${apiBaseUrl}${path}`, {
      ...requestInit,
      headers,
      cache: 'no-store',
      signal: controller.signal,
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

  const contentType = response.headers.get('content-type')?.toLowerCase() ?? '';
  const responseText = await response.text().catch(() => '');
  let payload: unknown = responseText;
  if (contentType.includes('json') && responseText.trim().length > 0) {
    try {
      payload = JSON.parse(responseText) as unknown;
    } catch {
      payload = null;
    }
  }

  if (!response.ok) {
    if (response.status === 401 && token) {
      window.dispatchEvent(new Event(unauthorizedSessionEvent));
    }

    const problem = (payload && typeof payload === 'object'
      ? payload
      : {}) as ProblemDetails;
    const fieldErrors = problem.errors || {};

    throw new ApiError(
      response.status,
      problem.title || `Request failed (${response.status})`,
      problem.detail || getFirstFieldError(fieldErrors),
      fieldErrors,
    );
  }

  if (responseText.trim().length === 0) return undefined as T;
  return payload as T;
}

export function getFieldError(
  fieldErrors: Record<string, string[]>,
  fieldName: string,
): string | undefined {
  const matchingKey = Object.keys(fieldErrors).find(
    (key) => key.toLocaleLowerCase() === fieldName.toLocaleLowerCase(),
  );

  return matchingKey ? fieldErrors[matchingKey]?.[0] : undefined;
}
