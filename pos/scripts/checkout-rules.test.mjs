import assert from 'node:assert/strict';
import test from 'node:test';
import { canPerformService } from '../src/shared/utils/employeeEligibility.ts';
import { hasDistinctPaymentMethods } from '../src/features/payments/paymentMethods.ts';
import { restorableInvoiceReservationKey } from '../src/features/checkout/invoiceReservationPolicy.ts';
import {
  joinDiscountReason,
  maxCustomDiscountReasonLength,
  splitDiscountReason,
} from '../src/features/cart/discountReasons.ts';

test('an active skilled employee can perform a POS service when appointment booking is off', () => {
  const employee = {
    isActive: true,
    isBookable: false,
    skills: [{ serviceId: 7, isActive: true, isBookable: false }],
  };
  assert.equal(canPerformService(employee, 7), true);
  assert.equal(canPerformService({ ...employee, isActive: false }, 7), false);
  assert.equal(canPerformService(employee, 8), false);
});

test('each split payment uses a different configured method', () => {
  assert.equal(hasDistinctPaymentMethods([]), true);
  assert.equal(hasDistinctPaymentMethods([4, 5]), true);
  assert.equal(hasDistinctPaymentMethods([4, 4]), false);
});

test('a held bill only reuses its invoice reservation for the same cashier and POS', () => {
  assert.equal(restorableInvoiceReservationKey('pos-original', 5, 5, 2, 2), 'pos-original');
  assert.equal(restorableInvoiceReservationKey('pos-original', 5, 6, 2, 2), null);
  assert.equal(restorableInvoiceReservationKey('pos-original', 5, 5, 2, 3), null);
  assert.equal(restorableInvoiceReservationKey('pos-original', null, 5, 2, 2), null);
  assert.equal(restorableInvoiceReservationKey('pos-original', 5, 5, null, 2), null);
  assert.equal(restorableInvoiceReservationKey(' '.repeat(101), 5, 5, 2, 2), null);
});

test('a discount reason keeps both its selected master reason and custom note', () => {
  const options = ['Promotion', 'Service recovery'];
  const reason = joinDiscountReason('Promotion', 'Festival offer');
  assert.deepEqual(splitDiscountReason(reason, options), {
    preset: 'Promotion',
    custom: 'Festival offer',
  });
  assert.equal(joinDiscountReason('', 'Customer request'), 'Customer request');
  assert.equal(
    joinDiscountReason('Promotion', 'x'.repeat(maxCustomDiscountReasonLength('Promotion'))).length,
    1000,
  );
  assert.equal(joinDiscountReason('Promotion', 'x'.repeat(1000)).length, 1000);
  assert.equal(joinDiscountReason('Promotion', 'Festival '), 'Promotion — Festival ');
  assert.deepEqual(
    splitDiscountReason('Promotion — Special', ['Promotion', 'Promotion — Special']),
    {
      preset: 'Promotion — Special',
      custom: '',
    },
  );
  assert.deepEqual(
    splitDiscountReason('Promotion — Special — Member', ['Promotion', 'Promotion — Special']),
    { preset: 'Promotion — Special', custom: 'Member' },
  );
});
