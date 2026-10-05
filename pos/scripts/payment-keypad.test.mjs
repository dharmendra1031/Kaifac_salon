import assert from 'node:assert/strict';
import test from 'node:test';
import { applyPaymentKey, isPaymentAmountText } from '../src/features/payments/paymentKeypad.ts';

test('first keypad digit replaces a selected amount', () => {
  assert.equal(applyPaymentKey('18.000', '5', 3, true), '5');
  assert.equal(applyPaymentKey('5', '0', 3, false), '50');
});

test('keypad respects currency decimal precision and leading zero', () => {
  assert.equal(applyPaymentKey('0', '.', 3, true), '0.');
  assert.equal(applyPaymentKey('0.', '1', 3, false), '0.1');
  assert.equal(applyPaymentKey('0.123', '4', 3, false), '0.123');
  assert.equal(applyPaymentKey('0', '0', 3, false), '0');
});

test('clear and backspace do not create a negative amount', () => {
  assert.equal(applyPaymentKey('12.3', 'backspace', 3, false), '12.');
  assert.equal(applyPaymentKey('12.3', 'clear', 3, false), '');
  assert.equal(applyPaymentKey('', 'backspace', 3, false), '');
});

test('typed amounts use the same decimal limit as the keypad', () => {
  assert.equal(isPaymentAmountText('18.500', 3), true);
  assert.equal(isPaymentAmountText('', 3), true);
  assert.equal(isPaymentAmountText('18.5000', 3), false);
  assert.equal(isPaymentAmountText('-1', 3), false);
  assert.equal(isPaymentAmountText('abc', 3), false);
});
