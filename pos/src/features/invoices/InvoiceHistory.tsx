import type { ReactNode } from 'react';
import type { PosSession } from '../../core/types';
import { InvoiceManagement as InvoiceWorkspace } from './InvoiceWorkspace';

/** Public invoice history/refund/void entry point. */
export interface InvoiceHistoryProps {
  languageControl: ReactNode;
  session: PosSession;
  onLogout: () => void;
  onSwitchBranch: (branchId: string) => Promise<void>;
}

export function InvoiceHistory(props: InvoiceHistoryProps) {
  return <InvoiceWorkspace {...props} />;
}
