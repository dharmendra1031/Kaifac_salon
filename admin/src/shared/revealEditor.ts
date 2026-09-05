export function revealEditor(editorId: string, preferredFieldId?: string): void {
  window.requestAnimationFrame(() => {
    window.requestAnimationFrame(() => {
      const editor = document.getElementById(editorId);
      if (!editor) return;
      editor.scrollIntoView({ behavior: 'smooth', block: 'start' });
      editor.classList.remove('editor-transition-highlight');
      void editor.offsetWidth;
      editor.classList.add('editor-transition-highlight');
      const preferred = preferredFieldId ? document.getElementById(preferredFieldId) : null;
      const fallback = editor.querySelector<HTMLElement>(
        'input:not([disabled]), select:not([disabled]), textarea:not([disabled]), button:not([disabled])',
      );
      (preferred instanceof HTMLElement ? preferred : fallback)?.focus({ preventScroll: true });
    });
  });
}
