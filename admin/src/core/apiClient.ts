import type { ProblemDetails } from './types';

const fallbackApiBaseUrl = 'https://localhost:7001';
const defaultTimeoutMilliseconds = 30_000;

export const unauthorizedSessionEvent = 'SALON:unauthorized-session';
export const apiMutationFeedbackEvent = 'SALON:api-mutation-feedback';

export type ApiMutationFeedback = {
  id: number;
  phase: 'pending' | 'success' | 'error';
  message?: string;
};

let mutationRequestId = 0;

const configuredApiBaseUrl = import.meta.env.VITE_API_BASE_URL?.trim() ?? '';

if (import.meta.env.PROD && configuredApiBaseUrl.length === 0) {
  throw new Error('VITE_API_BASE_URL must be configured for production builds.');
}

export const apiBaseUrl = configuredApiBaseUrl === '/'
  ? window.location.origin
  : (configuredApiBaseUrl || fallbackApiBaseUrl).replace(/\/+$/, '');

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

  headers.set('Accept', accept);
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

  try {
    const response = await fetch(`${apiBaseUrl}${path}`, {
      ...requestInit,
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
    // Persisted entity IDs are numeric end-to-end. Do not guess keys ending in
    // "Id": technical values such as installationId are intentionally strings.
    return JSON.parse(responseText) as unknown;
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

  const problem = (payload && typeof payload === 'object' ? payload : {}) as ProblemDetails;
  const fieldErrors = problem.errors || {};

  throw new ApiError(
    response.status,
    problem.title || `Request failed (${response.status})`,
    problem.detail || getFirstFieldError(fieldErrors),
    fieldErrors,
  );
}

export async function apiRequest<T>(path: string, options: ApiRequestOptions = {}): Promise<T> {
  const method = (options.method ?? 'GET').toUpperCase();
  const showsMutationFeedback =
    ['POST', 'PUT', 'PATCH', 'DELETE'].includes(method) &&
    !path.startsWith('/api/auth/') &&
    !path.startsWith('/api/setup/');
  const feedbackId = showsMutationFeedback ? ++mutationRequestId : 0;

  if (showsMutationFeedback) dispatchMutationFeedback({ id: feedbackId, phase: 'pending' });

  try {
    const { response, token } = await sendRequest(
      path,
      options,
      'application/json, application/problem+json',
    );

    if (response.status === 204) {
      dispatchMutationFeedback({ id: feedbackId, phase: 'success' });
      return undefined as T;
    }

    const contentType = response.headers.get('content-type')?.toLowerCase() ?? '';
    const responseText = await response.text().catch(() => '');
    const payload = parsePayload(responseText, contentType);

    if (!response.ok) throwResponseError(response, token, payload);
    dispatchMutationFeedback({ id: feedbackId, phase: 'success' });
    if (responseText.trim().length === 0) return undefined as T;
    return payload as T;
  } catch (error) {
    if (showsMutationFeedback) {
      dispatchMutationFeedback({
        id: feedbackId,
        phase: 'error',
        message: error instanceof Error ? error.message : undefined,
      });
    }
    throw error;
  }
}

function dispatchMutationFeedback(detail: ApiMutationFeedback) {
  if (detail.id === 0) return;
  window.dispatchEvent(new CustomEvent<ApiMutationFeedback>(apiMutationFeedbackEvent, { detail }));
}

export async function apiBlobRequest(path: string, options: ApiRequestOptions = {}): Promise<Blob> {
  const { response, token } = await sendRequest(
    path,
    options,
    'application/pdf, text/csv, application/octet-stream, application/problem+json, application/json',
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
