import assert from 'node:assert/strict';
import test from 'node:test';
import { ApiError } from '../src/shared/api/apiClient.ts';
import {
  isSaleKeyConflict,
  isUncertainSaleCompletionError,
} from '../src/features/checkout/completionState.ts';

test('a reused sale key is a definite conflict, not an uncertain payment outcome', () => {
  const conflict = new ApiError(
    409,
    'Conflict',
    'The idempotency key was used for a different POS sale.',
  );
  assert.equal(isSaleKeyConflict(conflict), true);
  assert.equal(isUncertainSaleCompletionError(conflict), false);
  assert.equal(isSaleKeyConflict(new ApiError(409, 'Conflict', 'The held bill changed.')), false);
  assert.equal(isSaleKeyConflict(new ApiError(0, 'Network error', 'Network failed.')), false);
});
