import { useState } from 'react';
import { persistTheme, readTheme, type UiTheme } from '../core/theme';

export function ThemeToggle({ compact = false }: { compact?: boolean }) {
  const [theme, setTheme] = useState<UiTheme>(() => readTheme());
  const nextTheme = theme === 'dark' ? 'light' : 'dark';
  const label = nextTheme === 'dark' ? 'Switch to dark theme' : 'Switch to light theme';

  function toggleTheme() {
    setTheme(nextTheme);
    persistTheme(nextTheme);
  }

  return (
    <button
      aria-label={label}
      className={`theme-toggle ${compact ? 'theme-toggle--compact' : ''}`.trim()}
      onClick={toggleTheme}
      title={label}
      type="button"
    >
      <span aria-hidden="true" className="theme-toggle__icon">{theme === 'dark' ? '☾' : '☀'}</span>
      {!compact && <span>{theme === 'dark' ? 'Dark' : 'Light'}</span>}
    </button>
  );
}
