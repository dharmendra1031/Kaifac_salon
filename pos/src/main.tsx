import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import { startBrandingRuntime } from './core/branding';
import { PosLocaleProvider } from './core/locale';
import './styles/pos.css';
import './styles/figma-fidelity.css';
import './styles/mobile-navigation.css';

const rootElement = document.getElementById('root');
if (!rootElement) {
  throw new Error('POS root element was not found.');
}

startBrandingRuntime();

createRoot(rootElement).render(
  <StrictMode>
    <PosLocaleProvider>
      <App />
    </PosLocaleProvider>
  </StrictMode>,
);
