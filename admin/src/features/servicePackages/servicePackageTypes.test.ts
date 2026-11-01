import assert from 'node:assert/strict';
import test from 'node:test';
import {
  emptyBranchPriceDraft,
  isServiceAssignedToBranch,
  type ServicePackageOptions,
} from './servicePackageTypes';

const options: ServicePackageOptions = {
  currencyCode: 'KWD',
  currencySymbol: 'KD',
  currencyDecimalDigits: 3,
  todayLocalDate: '2026-11-01',
  canManagePackageMaster: true,
  branches: [
    { id: 105, code: 'A', name: 'Main', isActive: true, canManage: true },
    { id: 109, code: 'B', name: 'Other', isActive: true, canManage: true },
  ],
  services: [
    {
      id: 21,
      code: 'CUT-B',
      nameEnglish: 'Haircut B',
      nameArabic: 'Haircut B',
      defaultPrice: 2,
      isActive: true,
      isCategoryActive: true,
      branchIds: [109],
    },
    {
      id: 22,
      code: 'CUT-A',
      nameEnglish: 'Haircut A',
      nameArabic: 'Haircut A',
      defaultPrice: 3,
      isActive: true,
      isCategoryActive: true,
      branchIds: [105],
    },
  ],
};

test('service eligibility follows active branch assignments', () => {
  assert.equal(isServiceAssignedToBranch(options.services[0]!, 105), false);
  assert.equal(isServiceAssignedToBranch(options.services[0]!, 109), true);
  assert.equal(isServiceAssignedToBranch(options.services[1]!, 105), true);
});

test('new price rule preselects a service assigned to the selected branch', () => {
  const draft = emptyBranchPriceDraft(options);

  assert.equal(draft.branchId, '105');
  assert.equal(draft.serviceId, '22');
  assert.equal(draft.price, '');
  assert.equal(draft.effectiveFrom, '2026-11-01');
});

test('new price rule requires service selection when no service belongs to branch', () => {
  const draft = emptyBranchPriceDraft({
    ...options,
    services: [options.services[0]!],
  });

  assert.equal(draft.branchId, '105');
  assert.equal(draft.serviceId, '');
});

test('older options payload remains readable during staggered deployment', () => {
  const legacyService = { ...options.services[0]!, branchIds: undefined };

  assert.equal(isServiceAssignedToBranch(legacyService, 105), true);
});
