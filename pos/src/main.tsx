import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import { startBrandingRuntime } from './core/branding';
import { PosLocaleProvider } from './core/locale';
import { startPosToolsLauncherGuard } from './core/posToolsLauncherGuard';
import './styles/pos.css';
import './styles/responsive-layout.css';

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
      <div className="keifac-attribution" aria-label="Powered by Keifac">
        <span>Powered By</span>
        <img src="/keifac-logo.png" alt="Keifac" />
      </div>
    </PosLocaleProvider>
  </StrictMode>,
);
