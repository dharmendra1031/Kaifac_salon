const privateStoragePrefixes = [
  'SALON:pos:active-draft:',
  'SALON:pos:held-bills:',
  'SALON:pos:held-ui:',
  'SALON:pos:pending-hold-ui:',
  'SALON:pos:pending-restore-ui:',
] as const;

export function clearPosPrivateData(): void {
  try {
    const keys = Array.from(
      { length: window.localStorage.length },
      (_, index) => window.localStorage.key(index),
    ).filter((key): key is string => Boolean(key));

    for (const key of keys) {
      if (privateStoragePrefixes.some((prefix) => key.startsWith(prefix))) {
        window.localStorage.removeItem(key);
      }
    }
  } catch {
    // Logout must continue when browser storage is unavailable.
  }
}
