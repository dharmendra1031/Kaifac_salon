import assert from 'node:assert/strict';
import test from 'node:test';
import {
  emptyBranchPriceDraft,
  isServiceAssignedToBranch,
} from '../src/features/servicePackages/servicePackageTypes.ts';

const options = {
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

test('service eligibility follows the assigned branch', () => {
  assert.equal(isServiceAssignedToBranch(options.services[0], 105), false);
  assert.equal(isServiceAssignedToBranch(options.services[0], 109), true);
  assert.equal(isServiceAssignedToBranch(options.services[1], 105), true);
});

test('new price preselects a service available in that branch', () => {
  const draft = emptyBranchPriceDraft(options);
  assert.equal(draft.branchId, '105');
  assert.equal(draft.serviceId, '22');
  assert.equal(draft.price, '');
  assert.equal(draft.effectiveFrom, '2026-11-01');
});

test('no eligible service leaves the price rule service empty', () => {
  const draft = emptyBranchPriceDraft({ ...options, services: [options.services[0]] });
  assert.equal(draft.branchId, '105');
  assert.equal(draft.serviceId, '');
});

test('missing assignment data blocks price changes during an incomplete rollout', () => {
  assert.equal(isServiceAssignedToBranch({ ...options.services[0], branchIds: undefined }, 109), false);
  assert.equal(
    emptyBranchPriceDraft({
      ...options,
      services: options.services.map((service) => ({ ...service, branchIds: undefined })),
    }).serviceId,
    '',
  );
});
