export type UiTheme = 'light' | 'dark';

const THEME_STORAGE_KEY = 'salon-ui-theme';

export function readTheme(): UiTheme {
  if (typeof window === 'undefined') return 'dark';
  const stored = window.localStorage.getItem(THEME_STORAGE_KEY);
  if (stored === 'light' || stored === 'dark') return stored;
  return window.matchMedia?.('(prefers-color-scheme: light)').matches ? 'light' : 'dark';
}

export function applyTheme(theme: UiTheme): void {
  if (typeof document === 'undefined') return;
  document.documentElement.dataset.theme = theme;
  document.documentElement.style.colorScheme = theme;
}

export function initializeTheme(): UiTheme {
  const theme = readTheme();
  applyTheme(theme);
  return theme;
}

export function persistTheme(theme: UiTheme): void {
  if (typeof window !== 'undefined') window.localStorage.setItem(THEME_STORAGE_KEY, theme);
  applyTheme(theme);
}
