import type { ReactNode } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosSession } from '../../core/types';
import { PosFrame, type PosNavigationItem } from '../../shared/PosFrame';
import { PosShell } from './PosShell';

type PosNavIconName = 'sale' | 'search' | 'cart';

export function PremiumPosShell({
  languageControl,
  session,
  onLogout,
  onSwitchBranch,
}: {
  languageControl: ReactNode;
  session: PosSession;
  onLogout: () => void;
  onSwitchBranch: (branchId: string) => Promise<void>;
}) {
  const { t } = usePosLocale();

  function focusPanel(selector: string) {
    document.querySelector(selector)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  const navigation: PosNavigationItem[] = [
    {
      id: 'sale',
      icon: <PosNavIcon name="sale" />,
      isActive: true,
      label: t('newSale'),
      onSelect: () => focusPanel('.catalog-panel'),
    },
    {
      id: 'search',
      icon: <PosNavIcon name="search" />,
      label: t('searchCatalog'),
      onSelect: () => focusPanel('.catalog-panel'),
    },
    {
      id: 'cart',
      icon: <PosNavIcon name="cart" />,
      label: t('cart'),
      onSelect: () => focusPanel('.cart-panel'),
    },
  ];

  return (
    <PosFrame
      appName={t('appName')}
      navigation={navigation}
      subtitle={t('pointOfSale')}
      userMeta={session.user.roles.map(formatRole).join(' · ') || formatRole(session.user.userType)}
      userName={session.user.fullName}
    >
      <PosShell
        languageControl={languageControl}
        session={session}
        onLogout={onLogout}
        onSwitchBranch={onSwitchBranch}
      />
    </PosFrame>
  );
}

function PosNavIcon({ name }: { name: PosNavIconName }) {
  const paths = {
    sale: (
      <>
        <rect x="3" y="3" width="7" height="7" rx="1.5" />
        <rect x="14" y="3" width="7" height="7" rx="1.5" />
        <rect x="3" y="14" width="7" height="7" rx="1.5" />
        <path d="M14 17.5h7M17.5 14v7" />
      </>
    ),
    search: (
      <>
        <circle cx="11" cy="11" r="6.5" />
        <path d="m16 16 4.5 4.5" />
      </>
    ),
    cart: (
      <>
        <path d="M3 4h2l2.1 10.1a2 2 0 0 0 2 1.6h7.8a2 2 0 0 0 2-1.6L20 8H6" />
        <circle cx="9" cy="20" r="1" />
        <circle cx="17" cy="20" r="1" />
      </>
    ),
  } satisfies Record<PosNavIconName, ReactNode>;

  return (
    <svg
      aria-hidden="true"
      fill="none"
      height="18"
      viewBox="0 0 24 24"
      width="18"
      stroke="currentColor"
      strokeLinecap="round"
      strokeLinejoin="round"
      strokeWidth="1.8"
    >
      {paths[name]}
    </svg>
  );
}

function formatRole(value: string): string {
  return value
    .replaceAll('_', ' ')
    .toLowerCase()
    .replace(/\b\w/g, (letter) => letter.toUpperCase());
}
