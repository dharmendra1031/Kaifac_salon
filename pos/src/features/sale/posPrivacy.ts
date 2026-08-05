const privateStoragePrefixes = [
  'kaifac:pos:active-draft:',
  'kaifac:pos:held-bills:',
  'kaifac:pos:held-ui:',
  'kaifac:pos:pending-hold-ui:',
  'kaifac:pos:pending-restore-ui:',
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
