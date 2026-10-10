import type { CountryCode } from '../../core/types';
import type { SetupFormState, SetupStep } from './setupTypes';

export const setupCountryRules = {
  KW: {
    defaultLanguageCode: 'ar',
    phoneDigits: 8,
    phoneCountryCode: '+965',
  },
  IN: {
    defaultLanguageCode: 'en',
    phoneDigits: 10,
    phoneCountryCode: '+91',
  },
} satisfies Record<
  CountryCode,
  {
    defaultLanguageCode: string;
    phoneDigits: number;
    phoneCountryCode: string;
  }
>;

export const initialSetupForm: SetupFormState = {
  countryCode: 'KW',
  salonCode: '',
  salonName: '',
  businessPhone: '',
  businessEmail: '',
  branchCode: 'MAIN',
  branchName: 'Main Branch',
  branchPhone: '',
  branchEmail: '',
  addressLine1: '',
  addressLine2: '',
  locality: '',
  administrativeArea: '',
  postalCode: '',
  ownerName: '',
  ownerEmail: '',
  ownerPhone: '',
  password: '',
  setupKey: '',
  enabledLanguageCodes: ['ar', 'en'],
  createStarterRoles: true,
};

export const setupLanguageOptions = {
  IN: [
    { code: 'en', label: 'English' },
    { code: 'hi', label: 'हिन्दी' },
  ],
  KW: [
    { code: 'ar', label: 'العربية' },
    { code: 'en', label: 'English' },
  ],
} satisfies Record<CountryCode, Array<{ code: string; label: string }>>;

export const setupSteps = [
  { number: '01', title: 'Business', caption: 'Salon identity' },
  { number: '02', title: 'Main branch', caption: 'Primary location' },
  { number: '03', title: 'Owner access', caption: 'Secure account' },
] as const;

export const setupFieldSteps: Record<string, SetupStep> = {
  countrycode: 0,
  saloncode: 0,
  salonname: 0,
  businessphone: 0,
  businessemail: 0,
  enabledlanguagecodes: 0,
  branchcode: 1,
  branchname: 1,
  branchphone: 1,
  branchemail: 1,
  addressline1: 1,
  addressline2: 1,
  locality: 1,
  administrativearea: 1,
  postalcode: 1,
  ownername: 2,
  owneremail: 2,
  ownerphone: 2,
  password: 2,
  setupkey: 2,
};
