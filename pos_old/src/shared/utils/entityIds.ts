/** Parses an API entity identifier without accepting zero, fractions, or unsafe integers. */
export function parseEntityId(value: unknown): number | null {
  const parsed = typeof value === 'number' ? value : Number(value);
  return Number.isSafeInteger(parsed) && parsed > 0 ? parsed : null;
}

export function requireEntityId(value: unknown, fieldName: string): number {
  const id = parseEntityId(value);
  if (id === null) throw new Error(`${fieldName} must be a positive integer.`);
  return id;
}
