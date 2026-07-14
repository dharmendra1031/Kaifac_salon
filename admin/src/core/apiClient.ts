import type { ProblemDetails } from './types';

const fallbackApiBaseUrl = 'https://localhost:7001';

export const unauthorizedSessionEvent = 'kaifac:unauthorized-session';

export const apiBaseUrl = (
  import.meta.env.VITE_API_BASE_URL?.trim() || fallbackApiBaseUrl
).replace(/\/+$/, '');

interface ApiRequestOptions extends RequestInit {
  token?: string;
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

export async function apiRequest<T>(
  path: string,
  options: ApiRequestOptions = {},
): Promise<T> {
  const { token, headers: suppliedHeaders, ...requestInit } = options;
  const headers = new Headers(suppliedHeaders);

  headers.set('Accept', 'application/json, application/problem+json');
  if (requestInit.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }

  if (token) {
    headers.set('Authorization', `Bearer ${token}`);
  }

  let response: Response;
  try {
    response = await fetch(`${apiBaseUrl}${path}`, {
      ...requestInit,
      headers,
      cache: 'no-store',
    });
  } catch {
    throw new ApiError(
      0,
      'Cannot connect to the server',
      'Confirm that the backend API is running and the HTTPS development certificate is trusted.',
    );
  }

  const contentType = response.headers.get('content-type')?.toLowerCase() ?? '';
  const isJsonResponse = contentType.includes('json');
  const payload = isJsonResponse
    ? await response.json().catch(() => null)
    : await response.text().catch(() => '');

  if (!response.ok) {
    if (response.status === 401 && token) {
      window.dispatchEvent(new Event(unauthorizedSessionEvent));
    }

    const problem = (payload && typeof payload === 'object'
      ? payload
      : {}) as ProblemDetails;

    throw new ApiError(
      response.status,
      problem.title || `Request failed (${response.status})`,
      problem.detail,
      problem.errors || {},
    );
  }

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
