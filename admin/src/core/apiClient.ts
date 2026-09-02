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

function isEntityIdKey(key: string): boolean {
  const normalized = key.toLocaleLowerCase();
  if (normalized === 'id') return true;
  if (!normalized.endsWith('id') && !normalized.endsWith('ids')) return false;

  // External/provider references can also be digit-only strings. They are not
  // database entity IDs, so keep those values untouched.
  return ![
    'external',
    'provider',
    'correlation',
    'trace',
    'request',
    'idempotency',
    'reference',
  ].some((prefix) => normalized.startsWith(prefix));
}

function normalizeEntityIdsForUi(value: unknown, key?: string): unknown {
  if (Array.isArray(value)) {
    const childKey = key?.toLocaleLowerCase().endsWith('ids') ? 'id' : undefined;
    return value.map((item) => normalizeEntityIdsForUi(item, childKey));
  }

  if (value && typeof value === 'object') {
    return Object.fromEntries(
      Object.entries(value).map(([childKey, childValue]) => [
        childKey,
        normalizeEntityIdsForUi(childValue, childKey),
      ]),
    );
  }

  if (
    typeof value === 'number' &&
    Number.isSafeInteger(value) &&
    key &&
    isEntityIdKey(key)
  ) {
    return String(value);
  }

  return value;
}

function normalizeEntityIdsForApi(value: unknown, key?: string): unknown {
  if (Array.isArray(value)) {
    const childKey = key?.toLocaleLowerCase().endsWith('ids') ? 'id' : undefined;
    return value.map((item) => normalizeEntityIdsForApi(item, childKey));
  }

  if (value && typeof value === 'object') {
    return Object.fromEntries(
      Object.entries(value).map(([childKey, childValue]) => [
        childKey,
        normalizeEntityIdsForApi(childValue, childKey),
      ]),
    );
  }

  if (typeof value === 'string' && key && isEntityIdKey(key)) {
    const normalized = value.trim();
    if (/^[1-9]\d*$/.test(normalized)) {
      const numeric = Number(normalized);
      if (Number.isSafeInteger(numeric)) return numeric;
    }
  }

  return value;
}

function normalizeJsonRequestBody(body: BodyInit | null | undefined): BodyInit | null | undefined {
  if (typeof body !== 'string' || body.trim().length === 0) return body;

  try {
    return JSON.stringify(normalizeEntityIdsForApi(JSON.parse(body) as unknown));
  } catch {
    // Non-JSON string bodies must pass through unchanged.
    return body;
  }
}

async function sendRequest(
  path: string,
  options: ApiRequestOptions,
  accept: string,
): Promise<{ response: Response; token?: string }> {
  const {
    token,
    headers: suppliedHeaders,
    timeoutMilliseconds = defaultTimeoutMilliseconds,
    signal: suppliedSignal,
    ...requestInit
  } = options;
  const headers = new Headers(suppliedHeaders);
  const normalizedBody = normalizeJsonRequestBody(requestInit.body);

  headers.set('Accept', accept);
  if (typeof normalizedBody === 'string' && !headers.has('Content-Type')) {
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

  try {
    const response = await fetch(`${apiBaseUrl}${path}`, {
      ...requestInit,
      body: normalizedBody,
      headers,
      cache: 'no-store',
      signal: controller.signal,
    });
    return { response, token };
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
}

function parsePayload(responseText: string, contentType: string): unknown {
  if (!contentType.includes('json') || responseText.trim().length === 0) return responseText;
  try {
    return normalizeEntityIdsForUi(JSON.parse(responseText) as unknown);
  } catch {
    return null;
  }
}

function throwResponseError(
  response: Response,
  token: string | undefined,
  payload: unknown,
): never {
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

export async function apiRequest<T>(
  path: string,
  options: ApiRequestOptions = {},
): Promise<T> {
  const { response, token } = await sendRequest(
    path,
    options,
    'application/json, application/problem+json',
  );

  if (response.status === 204) return undefined as T;

  const contentType = response.headers.get('content-type')?.toLowerCase() ?? '';
  const responseText = await response.text().catch(() => '');
  const payload = parsePayload(responseText, contentType);

  if (!response.ok) throwResponseError(response, token, payload);
  if (responseText.trim().length === 0) return undefined as T;
  return payload as T;
}

export async function apiBlobRequest(
  path: string,
  options: ApiRequestOptions = {},
): Promise<Blob> {
  const { response, token } = await sendRequest(
    path,
    options,
    'text/csv, application/octet-stream, application/problem+json, application/json',
  );

  if (!response.ok) {
    const contentType = response.headers.get('content-type')?.toLowerCase() ?? '';
    const responseText = await response.text().catch(() => '');
    throwResponseError(response, token, parsePayload(responseText, contentType));
  }

  // Export bhi same timeout, 401 handling aur auth header use karega.
  return response.blob();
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
