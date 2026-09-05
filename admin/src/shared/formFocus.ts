export type FieldIdMap = Record<string, string>;

export function focusField(fieldId: string): void {
  window.requestAnimationFrame(() => {
    const control = document.getElementById(fieldId);
    if (!(control instanceof HTMLElement)) return;
    control.focus();
    control.scrollIntoView({ block: 'center', behavior: 'smooth' });
  });
}

export function focusFirstErrorField(
  fieldErrors: Record<string, string[]> | undefined,
  fieldIds: FieldIdMap,
): void {
  if (!fieldErrors) return;
  const errorKeys = Object.keys(fieldErrors);
  if (errorKeys.length === 0) return;

  const normalizedIds = new Map(
    Object.entries(fieldIds).map(([key, id]) => [key.toLocaleLowerCase(), id]),
  );
  const firstId = errorKeys
    .map((key) => normalizedIds.get(key.toLocaleLowerCase()))
    .find((value): value is string => Boolean(value));

  if (firstId) focusField(firstId);
}
