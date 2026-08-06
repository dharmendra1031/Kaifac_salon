import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import { startBrandingRuntime } from './core/branding';
import { PosLocaleProvider } from './core/locale';
import { startPosToolsLauncherGuard } from './core/posToolsLauncherGuard';
import './styles/pos.css';
import './styles/figma-fidelity.css';
import './styles/mobile-navigation.css';
import './styles/browser-regression-fixes.css';

const rootElement = document.getElementById('root');
if (!rootElement) {
  throw new Error('POS root element was not found.');
}

startBrandingRuntime();
startPosToolsLauncherGuard();

createRoot(rootElement).render(
  <StrictMode>
    <PosLocaleProvider>
      <App />
    </PosLocaleProvider>
  </StrictMode>,
);
