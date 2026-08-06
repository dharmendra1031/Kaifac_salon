import { OPEN_POS_TOOLS_EVENT } from './posEvents';

const fallbackId = 'pos-tools-launcher-guard';

export function startPosToolsLauncherGuard(): void {
  if (typeof document === 'undefined') return;

  let frame = 0;
  const scheduleSync = () => {
    window.cancelAnimationFrame(frame);
    frame = window.requestAnimationFrame(syncRuntimeControls);
  };

  const observer = new MutationObserver(scheduleSync);
  observer.observe(document.documentElement, {
    attributes: true,
    attributeFilter: ['aria-current', 'class'],
    characterData: true,
    childList: true,
    subtree: true,
  });
  window.addEventListener('resize', scheduleSync);
  window.addEventListener('load', scheduleSync);
  scheduleSync();

  function syncRuntimeControls() {
    syncMobileNavigation(scheduleSync);
    syncToolsLauncher();
  }

  function syncToolsLauncher() {
    const fallback = document.getElementById(fallbackId);
    const realLauncher = document.querySelector<HTMLButtonElement>(
      '.phase-five-launcher:not([data-pos-tools-fallback])',
    );

    if (realLauncher && isVisible(realLauncher)) {
      fallback?.remove();
      return;
    }

    const authenticatedShell = document.querySelector(
      '.enterprise-pos-shell, .modern-pos-shell, .phase-five-shell',
    );
    if (!authenticatedShell) {
      fallback?.remove();
      return;
    }

    if (fallback) return;

    const button = document.createElement('button');
    button.id = fallbackId;
    button.type = 'button';
    button.className = 'phase-five-launcher pos-tools-launcher-guard';
    button.dataset.posToolsFallback = 'true';
    button.setAttribute('aria-label', 'POS tools');
    button.setAttribute('title', 'POS tools');
    button.innerHTML = `
      <svg aria-hidden="true" focusable="false" viewBox="0 0 24 24" width="20" height="20">
        <path d="M4 7h9M17 7h3M4 17h3M11 17h9M13 4v6M7 14v6" fill="none" stroke="currentColor" stroke-linecap="round" stroke-width="1.8"></path>
        <circle cx="15" cy="7" r="2" fill="none" stroke="currentColor" stroke-width="1.8"></circle>
        <circle cx="9" cy="17" r="2" fill="none" stroke="currentColor" stroke-width="1.8"></circle>
      </svg>
      <span>POS tools</span>
    `;
    button.addEventListener('click', requestToolsOpen);

    const invoiceLauncher = document.querySelector<HTMLElement>('.phase-four-launcher');
    if (invoiceLauncher?.parentElement) {
      invoiceLauncher.insertAdjacentElement('afterend', button);
    } else {
      authenticatedShell.appendChild(button);
    }
  }
}

function syncMobileNavigation(scheduleSync: () => void): void {
  const shell = document.querySelector<HTMLElement>('.modern-pos-shell');
  const railButton = document.querySelector<HTMLButtonElement>(
    '.figma-pos-rail nav button:first-child',
  );
  const viewButtons = Array.from(
    document.querySelectorAll<HTMLButtonElement>('.modern-mobile-tabs button'),
  );
  const catalogButton = viewButtons[0];
  const cartButton = viewButtons[1];

  if (!shell || !railButton || !catalogButton || !cartButton) return;

  const cartIsActive =
    shell.classList.contains('mobile-view-cart') ||
    cartButton.getAttribute('aria-current') === 'page';
  const cartLabel = cartButton.textContent?.trim() || 'Cart';
  const nextLabel = cartIsActive ? 'Catalog' : cartLabel;

  if (railButton.getAttribute('aria-label') !== nextLabel) {
    railButton.setAttribute('aria-label', nextLabel);
  }
  replaceDirectText(railButton, cartIsActive ? 'Catalog' : 'Cart');

  if (railButton.dataset.mobileViewToggle === 'true') return;
  railButton.dataset.mobileViewToggle = 'true';
  railButton.addEventListener(
    'click',
    (event) => {
      event.preventDefault();
      event.stopImmediatePropagation();

      const currentShell = document.querySelector<HTMLElement>('.modern-pos-shell');
      const currentButtons = Array.from(
        document.querySelectorAll<HTMLButtonElement>('.modern-mobile-tabs button'),
      );
      const currentCatalog = currentButtons[0];
      const currentCart = currentButtons[1];
      if (!currentShell || !currentCatalog || !currentCart) return;

      const currentlyShowingCart =
        currentShell.classList.contains('mobile-view-cart') ||
        currentCart.getAttribute('aria-current') === 'page';
      (currentlyShowingCart ? currentCatalog : currentCart).click();
      window.setTimeout(scheduleSync, 0);
    },
    true,
  );
}

function replaceDirectText(button: HTMLButtonElement, value: string): void {
  const textNode = Array.from(button.childNodes).find(
    (node) => node.nodeType === Node.TEXT_NODE && node.textContent?.trim(),
  );
  if (textNode) {
    if (textNode.textContent?.trim() !== value) textNode.textContent = value;
    return;
  }
  button.append(document.createTextNode(value));
}

function requestToolsOpen(): void {
  let attempt = 0;
  const open = () => {
    const realLauncher = document.querySelector<HTMLButtonElement>(
      '.phase-five-launcher:not([data-pos-tools-fallback])',
    );
    if (realLauncher) {
      realLauncher.click();
    } else {
      window.dispatchEvent(new CustomEvent(OPEN_POS_TOOLS_EVENT, { detail: 'held' }));
    }

    attempt += 1;
    if (!document.getElementById('pos-tools-dialog') && attempt < 20) {
      window.setTimeout(open, 50);
    }
  };
  open();
}

function isVisible(element: HTMLElement): boolean {
  const style = window.getComputedStyle(element);
  return style.display !== 'none' &&
    style.visibility !== 'hidden' &&
    Number.parseFloat(style.opacity || '1') > 0 &&
    element.getClientRects().length > 0;
}
