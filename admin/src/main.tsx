import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import { AuthProvider } from './app/AuthProvider';
import { LocaleProvider } from './app/LocaleProvider';
import { startBrandingRuntime } from './core/branding';

// Foundation tokens and global defaults.
import './styles/tokens.css';
import './styles/global.css';
import './styles/locale.css';

// Shared controls, layouts and route systems.
import './styles/admin-structure.css';
import './styles/controls.css';
import './styles/media-upload.css';
import './styles/admin-system.css';
import './styles/admin-routes.css';
import './styles/admin-primitives.css';
import './styles/resource-dialogs.css';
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
import './features/employees/employees-mobile.css';
import './features/employees/employee-responsive.css';
import './features/employees/employee-directory.css';
import './features/payroll/payroll.css';
import './features/products/products.css';
import './features/setup/setup-hardening.css';
import './features/appointments/appointments.css';

// Shared responsive behavior.
import './styles/responsive-content.css';
import './styles/table-alignment.css';

// Route-specific structure.
import './features/loyalty/loyalty.css';
import './features/services/services.css';

// Final production visual and form-control layers.
import './styles/admin-premium-system.css';
import './styles/form-controls.css';
import './styles/auth-login-polish.css';
import './styles/visual-first.css';
import './styles/responsive-forms.css';
import './styles/field-labels.css';
import './features/reports/reports-fixes.css';

const rootElement = document.getElementById('root');
if (!rootElement) {
  throw new Error('Admin root element was not found.');
}

startBrandingRuntime();

createRoot(rootElement).render(
  <StrictMode>
    <LocaleProvider>
      <AuthProvider>
        <App />
        <div className="keifac-attribution" aria-label="Powered by Keifac">
          <span>POWERED BY</span>
          <img src="/keifac-logo.png" alt="Keifac" />
        </div>
      </AuthProvider>
    </LocaleProvider>
  </StrictMode>,
);
