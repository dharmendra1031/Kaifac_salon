import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import { AuthProvider } from './app/AuthProvider';
import { LocaleProvider } from './app/LocaleProvider';
// 1. Base design tokens, then the real Kaifac brand palette override (teal/mint,
//    matching the logo) so every component below reads the correct brand colors.
import './styles/tokens.css';
import './styles/keifac-brand-theme.css';
import './styles/global.css';
import './styles/locale.css';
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

// 2. Feature-level styles that were written for these pages but never wired
//    into the build, so these pages were rendering without their intended styling.
import './features/attendance/attendance.css';
import './features/commissions/commissions.css';
import './features/employees/employees.css';
import './features/employees/employee-responsive.css';
import './features/payroll/payroll.css';
import './features/products/products.css';
import './features/setup/setup-hardening.css';
import './features/appointments/appointments.css';

// 3. Final premium presentation layer — must load last so it can finish/polish
//    every component above without changing routing, state or business logic.
import './styles/premium-theme.css';
import './styles/loyalty-contrast-fix.css';
import './styles/sidebar-theme.css';
import './styles/responsive-content.css';
import './styles/table-alignment.css';
import './styles/premium-contrast-modern.css';
import './styles/product-polish.css';
// Keep the official asset last so presentation layers cannot replace or hide it.
import './styles/official-logo.css';
// Keep the native branch select aligned with the dark sidebar after all global form styles.
import './styles/sidebar-branch-fix.css';
// Services page-only table and action polish.
import './styles/services-page-polish.css';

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
