import type { PosCatalogItem, PosItemType } from '../../core/types';

interface ItemTypeCopy {
  membership: string;
  package: string;
  product: string;
  service: string;
}

export type PosItemIdentity = Pick<PosCatalogItem, 'id' | 'type'>;

/** Numeric IDs are scoped to each item table, so type must be part of UI line identity. */
export function posItemKey(item: PosItemIdentity): string {
  return `${item.type}:${item.id}`;
}

export function samePosItem(
  left: PosItemIdentity,
  right: PosItemIdentity,
): boolean {
  return left.id === right.id && left.type === right.type;
}

export function itemTypeLabel(type: PosItemType, copy: ItemTypeCopy): string {
  if (type === 'SERVICE') return copy.service;
  if (type === 'PRODUCT') return copy.product;
  if (type === 'MEMBERSHIP') return copy.membership;
  return copy.package;
}
