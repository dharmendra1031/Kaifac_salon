export function resetActiveBranchStorage(salonId: number, userId: number, branchId: number, posNo: number) {
  const identity = `${salonId}:${userId}:${branchId}:${posNo}`;
  const localKeys = [
    `SALON:pos:held-bills:${salonId}:${branchId}`,
    `SALON:pos:active-checkout-context:${branchId}`,
    `SALON:pos:active-draft:${branchId}`,
    `SALON:pos:active-held-bill:${branchId}`,
    `SALON:pos:pending-hold-ui:${branchId}`,
    `SALON:pos:pending-restore-ui:${branchId}`,
  ];
  const sessionKeys = [
    `SALON:pos:pending-sale-completion:${identity}`,
    `pos:invoice-number:${identity}`,
  ];

  for (const key of localKeys) window.localStorage.removeItem(key);
  for (const key of sessionKeys) window.sessionStorage.removeItem(key);
}
