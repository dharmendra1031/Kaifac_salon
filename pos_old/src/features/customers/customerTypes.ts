import type { PosCustomerSummary } from '../../core/types';

export type SelectedCustomer = Pick<PosCustomerSummary, 'id' | 'code' | 'fullName' | 'mobile'>;
