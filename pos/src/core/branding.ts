import { apiBaseUrl } from '../shared/api/apiBaseUrl';

type PublicBranding = {
  salonCode: string;
  salonName: string;
  logoUrl: string | null;
  businessPhone: string | null;
  businessEmail: string | null;
};

const fallbackName = 'Salon';
const fallbackCode = 'SALON';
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

async function loadBranding(): Promise<void> {
  if (!apiBaseUrl) return;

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
    document.title = `${fallbackName} POS`;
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
  document.title = `${salonName} POS`;
  document.documentElement.dataset.salonName = salonName;
  document.documentElement.dataset.salonCode = salonCode;

  setAllText('.figma-pos-rail__brand strong', `${salonName} POS`);
  setAllText('.modern-pos-brand strong', salonName);
  setAllText('[data-brand-name]', salonName);
  setAllText('.login-card .eyebrow', salonName);

  const initial = salonName.charAt(0).toUpperCase();
  if (initial) setAllText('.figma-pos-rail__brand > span', initial);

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
  document
    .querySelectorAll<HTMLImageElement>(
      '.modern-pos-brand img, img[data-brand-logo], .login-card img.brand-mark',
    )
    .forEach((image) => {
      image.hidden = !logoUrl;
      if (logoUrl && image.src !== logoUrl) image.src = logoUrl;
      image.alt = logoUrl ? salonName : '';
      image.onerror = () => {
        image.hidden = true;
      };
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

function setAllText(selector: string, value: string): void {
  document.querySelectorAll<HTMLElement>(selector).forEach((element) => {
    if (element.textContent !== value) element.textContent = value;
  });
}
