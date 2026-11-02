const configuredBaseUrl = import.meta.env?.VITE_API_BASE_URL?.trim() ?? '';

// '/' routes API and media through the same host as the deployed POS.
export const apiBaseUrl =
  configuredBaseUrl === '/' ? window.location.origin : configuredBaseUrl.replace(/\/+$/, '');
