import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import { AuthProvider } from './app/AuthProvider';
import { LocaleProvider } from './app/LocaleProvider';

// Foundation tokens and global defaults.
import './styles/tokens.css';
import './styles/keifac-brand-theme.css';
import './styles/global.css';
import './styles/locale.css';

// Shared controls, layouts and route systems.
import './styles/shopify-system-v2.css';
import './styles/controls.css';
import './styles/form-controls.css';
import './styles/media-upload.css';
import './styles/admin-system.css';
import './styles/admin-routes.css';
import './styles/admin-primitives.css';
import './styles/resource-dialogs.css';
import './styles/dashboard.css';
import './styles/dashboard-system.css';
import './styles/appointments-system.css';
import './styles/inventory-system.css';
import './styles/administration-system.css';
import './styles/growth-system.css';
import './styles/auth-system.css';
import './styles/setup-wizard.css';

// Feature-owned styles.
import './features/attendance/attendance.css';
import './features/commissions/commissions.css';
import './features/employees/employees.css';
import './features/employees/employee-responsive.css';
import './features/payroll/payroll.css';
import './features/products/products.css';
import './features/setup/setup-hardening.css';
import './features/appointments/appointments.css';

// Final compatibility and presentation layers.
import './styles/premium-theme.css';
import './styles/responsive-content.css';
import './styles/table-alignment.css';
import './styles/premium-contrast-modern.css';
import './styles/product-polish.css';
import './styles/sidebar.css';
import './styles/official-logo.css';

// Route-specific overrides that must follow the global presentation layer.
import './features/loyalty/loyalty.css';
import './features/services/services.css';

const rootElement = document.getElementById('root');
if (!rootElement) {
  throw new Error('Admin root element was not found.');
}

createRoot(rootElement).render(
  <StrictMode>
    <LocaleProvider>
      <AuthProvider>
        <App />
      </AuthProvider>
    </LocaleProvider>
  </StrictMode>,
);