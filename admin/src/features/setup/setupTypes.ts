import type { CountryCode } from '../../core/types';

export type SetupStep = 0 | 1 | 2;
export type ValidationErrors = Record<string, string>;

export interface SetupFormState {
  countryCode: CountryCode;
  salonCode: string;
  salonName: string;
  businessPhone: string;
  businessEmail: string;
  branchCode: string;
  branchName: string;
  branchPhone: string;
  branchEmail: string;
  addressLine1: string;
  addressLine2: string;
  locality: string;
  administrativeArea: string;
  postalCode: string;
  ownerName: string;
  ownerEmail: string;
  ownerPhone: string;
  password: string;
  setupKey: string;
  enabledLanguageCodes: string[];
  createStarterRoles: boolean;
}
