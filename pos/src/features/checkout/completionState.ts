import { ApiError } from '../../shared/api/apiClient.ts';

/**
 * Network/timeout and server-side 5xx responses can happen after the database commit.
 * Treat them as an unknown financial outcome until the same idempotent request resolves.
 */
export function isUncertainSaleCompletionError(error: unknown): boolean {
  return (
    error instanceof ApiError && (error.status === 0 || error.status === 408 || error.status >= 500)
  );
}

export function isSaleKeyConflict(error: unknown): boolean {
  return (
    error instanceof ApiError &&
    error.status === 409 &&
    error.message === 'The idempotency key was used for a different POS sale.'
  );
}
