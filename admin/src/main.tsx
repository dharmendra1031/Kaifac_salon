import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import { AuthProvider } from './app/AuthProvider';
import { LocaleProvider } from './app/LocaleProvider';
import './styles/tokens.css';
import './styles/global.css';
import './styles/locale.css';
import './styles/official-logo.css';
import './styles/shopify-system-v2.css';
import './styles/project-layout-fix.css';
import './styles/controls.css';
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
