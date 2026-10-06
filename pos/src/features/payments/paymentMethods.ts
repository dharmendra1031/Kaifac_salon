export function hasDistinctPaymentMethods(methodIds: number[]): boolean {
  return new Set(methodIds).size === methodIds.length;
}
