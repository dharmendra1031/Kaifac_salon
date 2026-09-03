import type { ReactNode } from 'react';
import type { PosSession } from '../../core/types';
import { PosCheckout as CheckoutWorkspace } from './CheckoutWorkspace';

/** Public checkout screen entry point.
 *
 * Developer rule: checkout screen ko consume karne ke liye isi component se start karo.
 * Large implementation ab CheckoutWorkspace me isolated hai aur feature-by-feature split hogi.
 */
export interface CheckoutPageProps {
  languageControl: ReactNode;
  session: PosSession;
  onLogout: () => void;
  onSwitchBranch: (branchId: string) => Promise<void>;
}

export function CheckoutPage(props: CheckoutPageProps) {
  return <CheckoutWorkspace {...props} />;
}
