import { useEffect } from 'react';

const controlSelector = 'input, select, textarea, button, [contenteditable="true"], [tabindex]';
const nativeArrowInputTypes = new Set([
  'checkbox',
  'radio',
  'range',
  'number',
  'date',
  'datetime-local',
  'time',
  'month',
  'week',
  'color',
  'file',
]);

function controlsIn(form: HTMLFormElement): HTMLElement[] {
  return Array.from(form.querySelectorAll<HTMLElement>(controlSelector)).filter((control) => {
    const rect = control.getBoundingClientRect();
    return (
      !control.hasAttribute('disabled') &&
      control.tabIndex !== -1 &&
      rect.width > 0 &&
      rect.height > 0
    );
  });
}

function focusSequential(target: HTMLElement, direction: 1 | -1): boolean {
  const form = target.closest('form');
  if (!(form instanceof HTMLFormElement)) return false;
  const controls = controlsIn(form);
  const next = controls[controls.indexOf(target) + direction];
  if (!next) return false;
  next.focus();
  return true;
}

function textCursorAllowsMove(input: HTMLInputElement, key: string): boolean {
  if (key !== 'ArrowLeft' && key !== 'ArrowRight') return true;
  const start = input.selectionStart;
  const end = input.selectionEnd;
  if (start === null || end === null || start !== end) return false;
  return key === 'ArrowLeft' ? start === 0 : end === input.value.length;
}

export function useFormKeyboardNavigation(): void {
  useEffect(() => {
    const navigate = (event: KeyboardEvent) => {
      if (
        event.defaultPrevented ||
        event.altKey ||
        event.ctrlKey ||
        event.metaKey ||
        event.shiftKey ||
        event.isComposing
      )
        return;
      const target = event.target;
      if (!(target instanceof HTMLElement) || !target.closest('form')) return;

      if (event.key === 'Enter') {
        if (
          target instanceof HTMLTextAreaElement ||
          target instanceof HTMLButtonElement ||
          target.isContentEditable
        )
          return;
        if (
          target instanceof HTMLInputElement &&
          ['checkbox', 'radio', 'submit', 'button'].includes(target.type)
        )
          return;
        if (focusSequential(target, 1)) event.preventDefault();
        return;
      }

      if (!['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'].includes(event.key)) return;
      if (
        target instanceof HTMLTextAreaElement ||
        target instanceof HTMLSelectElement ||
        target.isContentEditable
      )
        return;
      if (target instanceof HTMLInputElement) {
        if (nativeArrowInputTypes.has(target.type)) return;
        if (!textCursorAllowsMove(target, event.key)) return;
      }
      const direction = event.key === 'ArrowRight' || event.key === 'ArrowDown' ? 1 : -1;
      if (focusSequential(target, direction)) event.preventDefault();
    };

    document.addEventListener('keydown', navigate);
    return () => document.removeEventListener('keydown', navigate);
  }, []);
}
