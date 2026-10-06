const separator = ' — ';
const maxReasonLength = 1000;

export function maxCustomDiscountReasonLength(preset: string) {
  return maxReasonLength - (preset ? preset.length + separator.length : 0);
}

export function splitDiscountReason(reason: string, options: string[]) {
  const preset =
    options.find((item) => reason === item) ??
    [...options]
      .sort((first, second) => second.length - first.length)
      .find((item) => reason.startsWith(item + separator));
  return {
    preset: preset ?? '',
    custom: preset
      ? reason.slice(preset.length + (reason === preset ? 0 : separator.length))
      : reason,
  };
}

export function joinDiscountReason(preset: string, custom: string) {
  const note = custom.slice(0, maxCustomDiscountReasonLength(preset));
  return preset && note ? `${preset}${separator}${note}` : preset || note;
}
