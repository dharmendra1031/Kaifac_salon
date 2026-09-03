export function omitKey<T extends Record<string, unknown>>(
  record: T,
  key: string | number,
): T {
  const next = { ...record };
  delete next[key];
  return next;
}

export function updateNumberRecord<T extends Record<string, number>>(
  record: T,
  key: string | number,
  value: number | null,
): T {
  return value ? { ...record, [key]: value } : omitKey(record, key);
}

export function pruneRecord<T extends Record<string, unknown>>(
  record: T,
  allowed: ReadonlySet<string>,
): T {
  const next = {} as T;
  Object.entries(record).forEach(([key, value]) => {
    if (allowed.has(key)) (next as Record<string, unknown>)[key] = value;
  });
  return next;
}
