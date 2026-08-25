import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import { startBrandingRuntime } from './core/branding';
import { PosLocaleProvider } from './core/locale';
import { initializeTheme } from './core/theme';
import './styles/pos.css';
import './styles/responsive-layout.css';
import './styles/ui-cleanup.css';
import './styles/theme.css';

const rootElement = document.getElementById('root');
if (!rootElement) {
  throw new Error('POS root element was not found.');
}

initializeTheme();
startBrandingRuntime();

createRoot(rootElement).render(
  <StrictMode>
    <PosLocaleProvider>
      <App />
    </PosLocaleProvider>
  </StrictMode>,
);
