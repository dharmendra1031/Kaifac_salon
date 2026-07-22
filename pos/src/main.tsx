import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import { PosLocaleProvider } from './core/locale';
import './phase5.css';
import './styles.css';
import './production-polish.css';
import './palette-lock.css';
import './checkout-redesign.css';
import './checkout-components.css';

const rootElement = document.getElementById('root');
if (!rootElement) {
  throw new Error('POS root element was not found.');
}

createRoot(rootElement).render(
  <StrictMode>
    <PosLocaleProvider>
      <App />
    </PosLocaleProvider>
  </StrictMode>,
);
