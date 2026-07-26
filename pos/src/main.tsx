import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import { PosLocaleProvider } from './core/locale';
import './pos-system.css';
import './phase-one-polish.css';
import './phase-one-ux.css';
import './phase-two.css';
import './phase-three.css';
import './phase-four.css';
import './phase-five.css';
import './premium-pos-ui.css';
import './premium-pos-phase-five.css';
import './modern-pos.css';
import './modern-pos-v3.css';
import './modern-pos-final-polish.css';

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
