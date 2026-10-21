import { apiBaseUrl } from './apiClient';

type PublicBranding = {
  salonCode: string;
  salonName: string;
  logoUrl: string | null;
  businessPhone: string | null;
  businessEmail: string | null;
};

const fallbackName = 'Salon';
const fallbackCode = 'SALON';
const brandingSelector = '.brand-mark, .admin-brand, [data-salon-brand]';
let currentBranding: PublicBranding | null = null;
let observer: MutationObserver | null = null;

export function startBrandingRuntime(): void {
  applyBranding({
    salonCode: fallbackCode,
    salonName: fallbackName,
    logoUrl: null,
    businessPhone: null,
    businessEmail: null,
  });
  observeBrandingNodes();
  void loadBranding();
}

export async function loadBranding(): Promise<void> {
  try {
    const response = await fetch(`${apiBaseUrl}/api/public/branding`, {
      headers: { Accept: 'application/json' },
      cache: 'no-store',
    });
    if (!response.ok) return;
    const payload = (await response.json()) as PublicBranding;
    if (!payload.salonName?.trim()) return;
    currentBranding = payload;
    applyBranding(payload);
  } catch {
    document.title = `${fallbackName} Admin`;
  }
}

function observeBrandingNodes(): void {
  if (observer) return;
  observer = new MutationObserver(() => {
    applyBranding(
      currentBranding ?? {
        salonCode: fallbackCode,
        salonName: fallbackName,
        logoUrl: null,
        businessPhone: null,
        businessEmail: null,
      },
    );
  });
  observer.observe(document.body, { childList: true, subtree: true });
}

function applyBranding(branding: PublicBranding): void {
  const salonName = branding.salonName.trim() || fallbackName;
  const salonCode = branding.salonCode?.trim() || fallbackCode;
  document.title = `${salonName} Admin`;
  document.documentElement.dataset.salonName = salonName;
  document.documentElement.dataset.salonCode = salonCode;

  const logoUrl = resolveMediaUrl(branding.logoUrl);
  const favicon = document.querySelector<HTMLLinkElement>('link[rel="icon"]');
  if (logoUrl) {
    const link = favicon ?? document.createElement('link');
    link.rel = 'icon';
    link.href = logoUrl;
    if (!favicon) document.head.append(link);
  } else {
    favicon?.remove();
  }
  document.querySelectorAll<HTMLElement>(brandingSelector).forEach((brand) => {
    brand
      .querySelectorAll<HTMLElement>('.brand-mark__text strong, [data-brand-name]')
      .forEach((element) => setText(element, salonName));
    brand
      .querySelectorAll<HTMLElement>('.brand-mark__text small, [data-brand-subtitle]')
      .forEach((element) => setText(element, 'Salon Admin'));
    brand.querySelectorAll<HTMLImageElement>('img').forEach((image) => {
      // The stored salon logo may be unreachable from another LAN device.
      // Never render the browser's broken-image placeholder while loading or
      // after an error. Keep the actual database logo if it loads successfully.
      const changesSource = Boolean(logoUrl && image.src !== logoUrl);
      image.alt = logoUrl ? salonName : '';
      image.hidden = !logoUrl || changesSource || !image.complete || image.naturalWidth === 0;
      image.onload = () => {
        image.hidden = false;
      };
      image.onerror = () => {
        image.hidden = true;
      };
      if (changesSource && logoUrl) image.src = logoUrl;
    });
  });

  document.querySelectorAll<HTMLElement>('.auth-brand-token').forEach((token) => {
    setText(token, salonName.charAt(0).toUpperCase() || 'S');
    token.setAttribute('aria-label', salonName);
    token.style.backgroundImage = logoUrl ? `url(${JSON.stringify(logoUrl)})` : '';
    token.style.color = logoUrl ? 'transparent' : '';
  });

  document.querySelectorAll<HTMLElement>('.auth-layout__brand-panel h1').forEach((heading) => {
    setText(heading, salonName.toUpperCase());
  });
}

function resolveMediaUrl(value: string | null): string | null {
  const trimmed = value?.trim();
  if (!trimmed) return null;
  try {
    return new URL(trimmed, `${apiBaseUrl}/`).toString();
  } catch {
    return null;
  }
}

function setText(element: HTMLElement, value: string): void {
  if (element.textContent !== value) element.textContent = value;
}
