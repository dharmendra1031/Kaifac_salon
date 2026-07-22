import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import { AuthProvider } from './app/AuthProvider';
import { LocaleProvider } from './app/LocaleProvider';
import './styles/tokens.css';
import './styles/global.css';
import './styles/locale.css';
import './styles/setup-wizard.css';
import './features/setup/setup-hardening.css';
import './styles/brand.css';
import './styles/dashboard.css';
import './styles/services.css';
import './styles/service-packages.css';
import './styles/customers.css';
import './styles/membership-plans.css';
import './styles/membership-subscriptions.css';
import './styles/loyalty.css';
import './styles/premium-theme.css';
import './styles/premium-contrast.css';
import './styles/premium-shine.css';
import './styles/loyalty-contrast-fix.css';
import './styles/official-logo.css';
import './styles/keifac-brand-theme.css';
import './styles/production-polish.css';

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
