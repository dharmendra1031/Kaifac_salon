import type { PosItemType } from '../../core/types';

interface ItemTypeCopy {
  membership: string;
  package: string;
  product: string;
  service: string;
}

export function itemTypeLabel(type: PosItemType, copy: ItemTypeCopy): string {
  if (type === 'SERVICE') return copy.service;
  if (type === 'PRODUCT') return copy.product;
  if (type === 'MEMBERSHIP') return copy.membership;
  return copy.package;
}
