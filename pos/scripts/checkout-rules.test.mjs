import assert from 'node:assert/strict';
import test from 'node:test';
import { compareCatalogPrices } from '../src/features/catalog/catalogUtils.ts';
import { canPerformService } from '../src/shared/utils/employeeEligibility.ts';
import { hasDistinctPaymentMethods } from '../src/features/payments/paymentMethods.ts';
import { restorableDraftKey } from '../src/features/checkout/draftKeyPolicy.ts';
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

test('a held bill only reuses its draft key for the same cashier and POS', () => {
  assert.equal(restorableDraftKey('pos-original', 5, 5, 2, 2), 'pos-original');
  assert.equal(restorableDraftKey('pos-original', 5, 6, 2, 2), null);
  assert.equal(restorableDraftKey('pos-original', 5, 5, 2, 3), null);
  assert.equal(restorableDraftKey('pos-original', null, 5, 2, 2), null);
  assert.equal(restorableDraftKey('pos-original', 5, 5, null, 2), null);
  assert.equal(restorableDraftKey(' '.repeat(101), 5, 5, 2, 2), null);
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

test('POS catalog sorts all visible types and filtered services by effective unit price', () => {
  const items = [
    { code: 'S1', type: 'SERVICE', unitPrice: 1.5, categoryId: 1 },
    { code: 'S2', type: 'SERVICE', unitPrice: 2, categoryId: 1 },
    { code: 'S3', type: 'SERVICE', unitPrice: 0.5, categoryId: 2 },
    { code: 'S4', type: 'SERVICE', unitPrice: 1.5, categoryId: 1 },
    { code: 'P1', type: 'PRODUCT', unitPrice: 0.25 },
  ];
  const codes = (list) => [...list].sort(compareCatalogPrices).map((item) => item.code);

  assert.deepEqual(codes(items), ['P1', 'S3', 'S1', 'S4', 'S2']);
  const services = items.filter((item) => item.type === 'SERVICE');
  assert.deepEqual(codes(services), ['S3', 'S1', 'S4', 'S2']);
  assert.deepEqual(codes(items.filter((item) => item.categoryId === 1)), ['S1', 'S4', 'S2']);
  assert.deepEqual(
    items.map((item) => item.code),
    ['S1', 'S2', 'S3', 'S4', 'P1'],
  );
});
