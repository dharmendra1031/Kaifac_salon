import type { PosCatalogItem } from '../../core/types';

export function mergeCatalogItems(
  current: PosCatalogItem[],
  incoming: PosCatalogItem[],
): PosCatalogItem[] {
  if (incoming.length === 0) return current;
  const merged = new Map(current.map((item) => [`${item.type}:${item.id}`, item] as const));
  incoming.forEach((item) => merged.set(`${item.type}:${item.id}`, item));
  return Array.from(merged.values());
}

export function compareCatalogPrices(a: PosCatalogItem, b: PosCatalogItem): number {
  return a.unitPrice - b.unitPrice;
}
