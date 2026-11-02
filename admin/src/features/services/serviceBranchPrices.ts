export interface ServiceBranchPriceRow {
  branchId: number;
  mode: 'base' | 'custom';
  price: string;
}

export interface SavedServiceBranchPrice {
  branchId: number;
  price: number;
}

export function branchPriceRowsForService(
  branchIds: number[],
  basePrice: number,
  customPrices: SavedServiceBranchPrice[],
): ServiceBranchPriceRow[] {
  const customByBranch = new Map(customPrices.map((item) => [item.branchId, item.price]));
  return branchIds.map((branchId) => {
    const customPrice = customByBranch.get(branchId);
    return {
      branchId,
      mode: customPrice === undefined ? 'base' : 'custom',
      price: String(customPrice ?? basePrice),
    };
  });
}

export function setBranchPriceMode(
  row: ServiceBranchPriceRow,
  mode: ServiceBranchPriceRow['mode'],
  basePrice: number,
): ServiceBranchPriceRow {
  return {
    ...row,
    mode,
    price: mode === 'base' || row.mode === 'base' ? String(basePrice) : row.price,
  };
}

export function setBranchPriceValue(
  row: ServiceBranchPriceRow,
  price: string,
): ServiceBranchPriceRow {
  return { ...row, price };
}
