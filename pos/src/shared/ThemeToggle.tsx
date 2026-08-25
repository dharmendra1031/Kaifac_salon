import { useState } from 'react';
import { persistTheme, readTheme, type UiTheme } from '../core/theme';

export function ThemeToggle() {
  const [theme, setTheme] = useState<UiTheme>(() => readTheme());
  const nextTheme = theme === 'dark' ? 'light' : 'dark';
  const label = nextTheme === 'dark' ? 'Switch to dark theme' : 'Switch to light theme';

  function toggleTheme() {
    setTheme(nextTheme);
    persistTheme(nextTheme);
  }

  return (
    <button aria-label={label} className="theme-toggle" onClick={toggleTheme} title={label} type="button">
      <span aria-hidden="true">{theme === 'dark' ? '☾' : '☀'}</span>
      <span>{theme === 'dark' ? 'Dark' : 'Light'}</span>
    </button>
  );
}
