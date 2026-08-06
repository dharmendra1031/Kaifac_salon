import { apiBaseUrl } from './apiClient';

type PublicBranding = {
  salonCode: string;
  salonName: string;
  logoUrl: string | null;
  businessPhone: string | null;
  businessEmail: string | null;
};

const fallbackName = 'Keifac Salon';
const brandingSelector = '.brand-mark, .admin-brand, [data-salon-brand]';
let currentBranding: PublicBranding | null = null;
let observer: MutationObserver | null = null;

export function startBrandingRuntime(): void {
  void loadBranding();
}

async function loadBranding(): Promise<void> {
  try {
    const response = await fetch(`${apiBaseUrl}/api/public/branding?salonCode=KEIFAC`, {
      headers: { Accept: 'application/json' },
      cache: 'no-store',
    });
    if (!response.ok) return;
    const payload = await response.json() as PublicBranding;
    if (!payload.salonName?.trim()) return;
    currentBranding = payload;
    applyBranding(payload);
    observeBrandingNodes();
  } catch {
    document.title = `${fallbackName} Admin`;
  }
}

function observeBrandingNodes(): void {
  if (observer) return;
  observer = new MutationObserver(() => {
    if (currentBranding) applyBranding(currentBranding);
  });
  observer.observe(document.body, { childList: true, subtree: true });
}

function applyBranding(branding: PublicBranding): void {
  const salonName = branding.salonName.trim();
  document.title = `${salonName} Admin`;
  document.documentElement.dataset.salonName = salonName;
  document.documentElement.dataset.salonCode = branding.salonCode;

  const logoUrl = resolveMediaUrl(branding.logoUrl);
  document.querySelectorAll<HTMLElement>(brandingSelector).forEach((brand) => {
    brand.querySelectorAll<HTMLElement>('.brand-mark__text strong, [data-brand-name]')
      .forEach((element) => setText(element, salonName));
    brand.querySelectorAll<HTMLElement>('.brand-mark__text small, [data-brand-subtitle]')
      .forEach((element) => setText(element, 'Salon Admin'));
    if (logoUrl) {
      brand.querySelectorAll<HTMLImageElement>('img').forEach((image) => {
        if (image.src !== logoUrl) image.src = logoUrl;
        image.alt = salonName;
      });
    }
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
