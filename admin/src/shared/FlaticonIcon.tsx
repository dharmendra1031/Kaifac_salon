export type FlaticonAssetName =
  | 'overview'
  | 'services'
  | 'packages'
  | 'customers'
  | 'membership'
  | 'subscriptions'
  | 'loyalty'
  | 'employees'
  | 'appointments'
  | 'products'
  | 'administration'
  | 'reports'
  | 'system'
  | 'branch'
  | 'permissions'
  | 'session'
  | 'brand';

const flaticonAssetUrls: Record<FlaticonAssetName, string> = {
  overview: 'https://cdn-icons-png.flaticon.com/512/4228/4228673.png',
  services: 'https://cdn-icons-png.flaticon.com/512/4228/4228674.png',
  packages: 'https://cdn-icons-png.flaticon.com/512/4228/4228676.png',
  customers: 'https://cdn-icons-png.flaticon.com/512/4228/4228678.png',
  membership: 'https://cdn-icons-png.flaticon.com/512/4228/4228680.png',
  subscriptions: 'https://cdn-icons-png.flaticon.com/512/4228/4228682.png',
  loyalty: 'https://cdn-icons-png.flaticon.com/512/4228/4228685.png',
  employees: 'https://cdn-icons-png.flaticon.com/512/4228/4228687.png',
  appointments: 'https://cdn-icons-png.flaticon.com/512/4228/4228689.png',
  products: 'https://cdn-icons-png.flaticon.com/512/4228/4228691.png',
  administration: 'https://cdn-icons-png.flaticon.com/512/4228/4228693.png',
  reports: 'https://cdn-icons-png.flaticon.com/512/4228/4228697.png',
  system: 'https://cdn-icons-png.flaticon.com/512/4228/4228674.png',
  branch: 'https://cdn-icons-png.flaticon.com/512/4228/4228676.png',
  permissions: 'https://cdn-icons-png.flaticon.com/512/4228/4228685.png',
  session: 'https://cdn-icons-png.flaticon.com/512/4228/4228693.png',
  brand: 'https://cdn-icons-png.flaticon.com/512/4228/4228674.png',
};

interface FlaticonIconProps {
  name: FlaticonAssetName;
  size?: number;
  className?: string;
}

export function FlaticonIcon({ name, size = 30, className = '' }: FlaticonIconProps) {
  return (
    <img
      alt=""
      aria-hidden="true"
      className={`flaticon-icon ${className}`}
      decoding="async"
      draggable={false}
      height={size}
      loading="lazy"
      referrerPolicy="no-referrer"
      src={flaticonAssetUrls[name]}
      width={size}
    />
  );
}
