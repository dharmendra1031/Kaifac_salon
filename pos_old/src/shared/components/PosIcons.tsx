import type { PosItemType } from '../../core/types';

const iconSize = 20;

export function SearchIcon() {
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <circle cx="11" cy="11" r="6" />
      <path d="m16 16 4 4" />
    </svg>
  );
}

export function CartIcon() {
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <path d="M4 5h2l2 10h9l2-7H7" />
      <circle cx="10" cy="19" r="1" />
      <circle cx="17" cy="19" r="1" />
    </svg>
  );
}

export function CustomerIcon() {
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <circle cx="12" cy="8" r="4" />
      <path d="M4 21c.6-4.2 3.2-6 8-6s7.4 1.8 8 6" />
    </svg>
  );
}

export function PlusIcon() {
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <path d="M12 5v14M5 12h14" />
    </svg>
  );
}

export function ArrowIcon() {
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <path d="m9 5 7 7-7 7" />
    </svg>
  );
}

export function PaymentIcon() {
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <rect x="3" y="5" width="18" height="14" rx="2" />
      <path d="M3 10h18M7 15h3" />
    </svg>
  );
}

export function SplitIcon() {
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <path d="M6 5v4c0 2 1 3 3 3h6c2 0 3 1 3 3v4" />
      <path d="m15 16 3 3 3-3M18 5v3" />
    </svg>
  );
}

export function BarcodeIcon() {
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <path d="M4 5v14M7 5v14M11 5v14M14 5v14M18 5v14M20 5v14" />
    </svg>
  );
}

export function PauseIcon() {
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <rect x="6" y="5" width="4" height="14" rx="1" />
      <rect x="14" y="5" width="4" height="14" rx="1" />
    </svg>
  );
}

export function CalendarIcon() {
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <rect x="3" y="5" width="18" height="16" rx="2" />
      <path d="M8 3v4m8-4v4M3 10h18m-13 4h3m2 0h3" />
    </svg>
  );
}

export function ChevronIcon() {
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <path d="m7 9 5 5 5-5" />
    </svg>
  );
}

export function ClockIcon() {
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <circle cx="12" cy="12" r="9" />
      <path d="M12 7v5l3 2" />
    </svg>
  );
}

export function TagIcon() {
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <path d="M4 4h7l9 9-7 7-9-9V4Z" />
      <circle cx="8" cy="8" r="1" />
    </svg>
  );
}

export function PackageIcon() {
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <path d="M4 8h16v12H4V8Zm-1-4h18v4H3V4Zm9 4v12" />
    </svg>
  );
}

export function CatalogTypeIcon({ type }: { type: PosItemType }) {
  if (type === 'SERVICE') {
    return (
      <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
        <path d="m4 19 6-6m4-4 6-6M8 5a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0Zm13 14a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0ZM8 19l12-12M4 3l7 7" />
      </svg>
    );
  }
  if (type === 'PRODUCT') {
    return (
      <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
        <path d="M7 7h10l1 14H6L7 7Zm3 0V5a2 2 0 0 1 4 0v2" />
      </svg>
    );
  }
  if (type === 'MEMBERSHIP') {
    return (
      <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
        <rect x="3" y="5" width="18" height="14" rx="3" />
        <path d="M7 10h4m-4 4h7m3-4h.01" />
      </svg>
    );
  }
  return (
    <svg aria-hidden="true" height={iconSize} viewBox="0 0 24 24" width={iconSize}>
      <path d="M4 8h16v12H4V8Zm-1-4h18v4H3V4Zm9 4v12M9 4c0 2 1 4 3 4m3-4c0 2-1 4-3 4" />
    </svg>
  );
}
