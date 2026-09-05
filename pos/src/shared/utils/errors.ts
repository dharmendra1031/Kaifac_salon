import { ApiError } from '../api/apiClient';

export function errorMessage(error: unknown, fallback: string): string {
  if (error instanceof ApiError) {
    return Object.values(error.fieldErrors).flat()[0] ?? error.message;
  }
  return error instanceof Error ? error.message : fallback;
}

export function isAbortError(error: unknown): boolean {
  return (
    error instanceof ApiError &&
    (error.title === 'Request cancelled' ||
      (error.status === 0 && error.message.includes('cancelled')))
  );
}
