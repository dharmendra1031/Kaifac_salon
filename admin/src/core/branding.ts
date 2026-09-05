import { apiBaseUrl } from './apiClient';

type PublicBranding = {
  salonCode: string;
  salonName: string;
  logoUrl: string | null;
  businessPhone: string | null;
  businessEmail: string | null;
};

const fallbackName = 'Saloon Burhan';
const fallbackCode = 'BURHAN';
const fallbackLogoUrl = new URL('/salon-logo.png', window.location.origin).toString();
const brandingSelector = '.brand-mark, .admin-brand, [data-salon-brand]';
let currentBranding: PublicBranding | null = null;
let observer: MutationObserver | null = null;

export function startBrandingRuntime(): void {
  applyBranding({
    salonCode: fallbackCode,
    salonName: fallbackName,
    logoUrl: fallbackLogoUrl,
    businessPhone: null,
    businessEmail: null,
  });
  observeBrandingNodes();
  void loadBranding();
}

async function loadBranding(): Promise<void> {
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
        logoUrl: fallbackLogoUrl,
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

  const logoUrl =
    branding.logoUrl === fallbackLogoUrl
      ? fallbackLogoUrl
      : (resolveMediaUrl(branding.logoUrl) ?? fallbackLogoUrl);
  document.querySelectorAll<HTMLElement>(brandingSelector).forEach((brand) => {
    brand
      .querySelectorAll<HTMLElement>('.brand-mark__text strong, [data-brand-name]')
      .forEach((element) => setText(element, salonName));
    brand
      .querySelectorAll<HTMLElement>('.brand-mark__text small, [data-brand-subtitle]')
      .forEach((element) => setText(element, 'Salon Admin'));
    brand.querySelectorAll<HTMLImageElement>('img').forEach((image) => {
      if (image.src !== logoUrl) image.src = logoUrl;
      image.alt = salonName;
      image.onerror = () => {
        if (image.src !== fallbackLogoUrl) image.src = fallbackLogoUrl;
      };
    });
  });

  document.querySelectorAll<HTMLElement>('.auth-brand-token').forEach((token) => {
    // Setup/login me sirf letter nahi, real salon/fallback logo dikhna chahiye.
    // Do background layers rakhte hain: configured image fail ho to local fallback blank box ko rokta hai.
    setText(token, salonName.charAt(0).toUpperCase() || 'K');
    token.setAttribute('aria-label', salonName);
    token.style.backgroundImage =
      logoUrl === fallbackLogoUrl
        ? `url(${JSON.stringify(fallbackLogoUrl)})`
        : `url(${JSON.stringify(logoUrl)}), url(${JSON.stringify(fallbackLogoUrl)})`;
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
