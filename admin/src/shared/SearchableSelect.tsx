import { useEffect, useMemo, useRef, useState } from 'react';
import './searchable-select.css';

export interface SearchableSelectOption {
  value: string;
  label: string;
}

interface SearchableSelectProps {
  id: string;
  value: string;
  options: SearchableSelectOption[];
  onChange: (value: string) => void;
  placeholder?: string;
  searchPlaceholder?: string;
  disabled?: boolean;
  required?: boolean;
}

export function SearchableSelect({
  id,
  value,
  options,
  onChange,
  placeholder = 'Select option',
  searchPlaceholder = 'Search...',
  disabled = false,
  required = false,
}: SearchableSelectProps) {
  const rootRef = useRef<HTMLDivElement>(null);
  const searchRef = useRef<HTMLInputElement>(null);
  const [isOpen, setIsOpen] = useState(false);
  const [query, setQuery] = useState('');

  const normalizedQuery = query.trim().toLocaleLowerCase();
  const visibleOptions = useMemo(() => {
    if (!normalizedQuery) return options;
    return options.filter((option) => option.label.toLocaleLowerCase().includes(normalizedQuery));
  }, [normalizedQuery, options]);

  const selectedOption = options.find((option) => option.value === value) ?? null;
  const menuId = `${id}-menu`;
  const optionOffset = required ? 0 : 1;

  useEffect(() => {
    if (!isOpen) return;

    const focusTimer = window.requestAnimationFrame(() => searchRef.current?.focus());
    const handlePointerDown = (event: MouseEvent) => {
      if (!rootRef.current?.contains(event.target as Node)) {
        setIsOpen(false);
        setQuery('');
      }
    };

    document.addEventListener('mousedown', handlePointerDown);
    return () => {
      window.cancelAnimationFrame(focusTimer);
      document.removeEventListener('mousedown', handlePointerDown);
    };
  }, [isOpen]);

  function closeMenu() {
    setIsOpen(false);
    setQuery('');
  }

  function selectOption(nextValue: string) {
    onChange(nextValue);
    closeMenu();
    window.requestAnimationFrame(() => {
      document.getElementById(id)?.focus();
    });
  }

  function focusOption(index: number) {
    const optionButtons = rootRef.current?.querySelectorAll<HTMLButtonElement>(
      '.searchable-select__option',
    );
    if (!optionButtons?.length) return;
    const safeIndex = Math.max(0, Math.min(index, optionButtons.length - 1));
    optionButtons[safeIndex]?.focus();
  }

  return (
    <div className="searchable-select" ref={rootRef}>
      <button
        aria-controls={menuId}
        aria-expanded={isOpen}
        aria-haspopup="listbox"
        aria-required={required || undefined}
        className="searchable-select__trigger"
        disabled={disabled}
        id={id}
        onClick={() => {
          if (disabled) return;
          setIsOpen((open) => !open);
          if (isOpen) setQuery('');
        }}
        onKeyDown={(event) => {
          if (disabled) return;
          if (event.key === 'ArrowDown' || event.key === 'Enter' || event.key === ' ') {
            event.preventDefault();
            setIsOpen(true);
          } else if (event.key === 'Escape') {
            closeMenu();
          }
        }}
        type="button"
      >
        <span className={selectedOption ? 'searchable-select__value' : 'searchable-select__placeholder'}>
          {selectedOption?.label ?? placeholder}
        </span>
        <span aria-hidden="true" className="searchable-select__chevron">
          ▾
        </span>
      </button>

      {isOpen && !disabled && (
        <div className="searchable-select__panel">
          <div className="searchable-select__search-wrap">
            <input
              aria-label={searchPlaceholder}
              autoComplete="off"
              className="searchable-select__search"
              onChange={(event) => setQuery(event.target.value)}
              onKeyDown={(event) => {
                if (event.key === 'ArrowDown') {
                  event.preventDefault();
                  focusOption(visibleOptions.length > 0 ? optionOffset : 0);
                } else if (event.key === 'Escape') {
                  event.preventDefault();
                  closeMenu();
                  document.getElementById(id)?.focus();
                }
              }}
              placeholder={searchPlaceholder}
              ref={searchRef}
              type="search"
              value={query}
            />
          </div>

          <div className="searchable-select__options" id={menuId} role="listbox">
            {!required && (
              <button
                aria-selected={value === ''}
                className={`searchable-select__option${value === '' ? ' is-selected' : ''}`}
                onClick={() => selectOption('')}
                onKeyDown={(event) => {
                  if (event.key === 'ArrowDown' && visibleOptions.length > 0) {
                    event.preventDefault();
                    focusOption(1);
                  } else if (event.key === 'ArrowUp') {
                    event.preventDefault();
                    searchRef.current?.focus();
                  } else if (event.key === 'Escape') {
                    event.preventDefault();
                    closeMenu();
                    document.getElementById(id)?.focus();
                  }
                }}
                role="option"
                type="button"
              >
                {placeholder}
              </button>
            )}

            {visibleOptions.map((option, index) => {
              const domIndex = index + optionOffset;
              return (
                <button
                  aria-selected={option.value === value}
                  className={`searchable-select__option${option.value === value ? ' is-selected' : ''}`}
                  key={option.value}
                  onClick={() => selectOption(option.value)}
                  onKeyDown={(event) => {
                    if (event.key === 'ArrowDown') {
                      event.preventDefault();
                      focusOption(domIndex + 1);
                    } else if (event.key === 'ArrowUp') {
                      event.preventDefault();
                      if (index === 0) searchRef.current?.focus();
                      else focusOption(domIndex - 1);
                    } else if (event.key === 'Escape') {
                      event.preventDefault();
                      closeMenu();
                      document.getElementById(id)?.focus();
                    }
                  }}
                  role="option"
                  type="button"
                >
                  <span>{option.label}</span>
                  {option.value === value && (
                    <span aria-hidden="true" className="searchable-select__check">
                      ✓
                    </span>
                  )}
                </button>
              );
            })}

            {visibleOptions.length === 0 && (
              <div className="searchable-select__empty">No matching options</div>
            )}
          </div>
        </div>
      )}
    </div>
  );
}
