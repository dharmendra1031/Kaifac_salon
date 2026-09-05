import { useMemo, useState } from 'react';
import { SelectInput, TextInput } from './ui';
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
  const [query, setQuery] = useState('');
  const normalizedQuery = query.trim().toLocaleLowerCase();
  const visibleOptions = useMemo(() => {
    if (!normalizedQuery) return options;
    return options.filter((option) => option.label.toLocaleLowerCase().includes(normalizedQuery));
  }, [normalizedQuery, options]);

  const selectedOption = options.find((option) => option.value === value);
  const selectOptions =
    selectedOption && !visibleOptions.some((option) => option.value === selectedOption.value)
      ? [selectedOption, ...visibleOptions]
      : visibleOptions;

  return (
    <div className="searchable-select">
      <TextInput
        aria-label={`${placeholder} search`}
        autoComplete="off"
        disabled={disabled}
        placeholder={searchPlaceholder}
        value={query}
        onChange={(event) => setQuery(event.target.value)}
      />
      <SelectInput
        disabled={disabled}
        id={id}
        required={required}
        value={value}
        onChange={(event) => onChange(event.target.value)}
      >
        <option value="">{placeholder}</option>
        {selectOptions.map((option) => (
          <option key={option.value} value={option.value}>
            {option.label}
          </option>
        ))}
      </SelectInput>
      {normalizedQuery && selectOptions.length === 0 && (
        <small className="searchable-select__empty">No matching options</small>
      )}
    </div>
  );
}
