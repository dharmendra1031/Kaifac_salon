const localPrivateStoragePrefixes = [
  'SALON:pos:active-draft:',
  'SALON:pos:active-held-bill:',
  'SALON:pos:pending-hold-ui:',
  'SALON:pos:pending-restore-ui:',
] as const;

const sessionPrivateStoragePrefixes = ['SALON:pos:pending-sale-completion:'] as const;

export function clearPosPrivateData(): void {
  clearStorage(window.localStorage, localPrivateStoragePrefixes);
  clearStorage(window.sessionStorage, sessionPrivateStoragePrefixes);

  // Server-side held bills business records hain; logout par sirf active checkout
  // linkage/draft/recovery state clear hota hai. Legacy held-bill storage migration tak preserve hota hai.
}

function clearStorage(storage: Storage, prefixes: readonly string[]): void {
  try {
    const keys = Array.from({ length: window.localStorage.length }, (_, index) =>
      window.localStorage.key(index),
    ).filter((key): key is string => Boolean(key));

    for (const key of keys) {
      if (prefixes.some((prefix) => key.startsWith(prefix))) storage.removeItem(key);
    }

    // Server-side held bills business records hain; logout par sirf active checkout
    // linkage/draft clear hota hai. Legacy held-bill storage migration tak preserve hota hai.
  } catch {
    // Logout must continue when browser storage is unavailable.
  }
}
