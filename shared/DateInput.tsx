import { useEffect, useRef, useState, type InputHTMLAttributes } from 'react';
import { formatDateInput, maskDateInput, parseDateInput } from './dateFormat';
import './dateInput.css';

interface DateInputProps
  extends Omit<
    InputHTMLAttributes<HTMLInputElement>,
    'type' | 'value' | 'defaultValue' | 'onChange' | 'min' | 'max'
  > {
  type?: 'date' | 'datetime-local';
  value: string;
  onChange: (iso: string) => void;
  min?: string;
  max?: string;
}

// Both Admin and POS use the same visible format; the native picker and state stay ISO.
export function DateInput({
  type = 'date',
  value,
  onChange,
  min,
  max,
  className = '',
  disabled,
  readOnly,
  required,
  onBlur,
  ...props
}: DateInputProps) {
  const withTime = type === 'datetime-local';
  const [text, setText] = useState(() => formatDateInput(value, withTime));
  const native = useRef<HTMLInputElement>(null);
  const input = useRef<HTMLInputElement>(null);
  const emittedValue = useRef<string | null>(null);
  useEffect(() => {
    // A partial/invalid edit clears the ISO value but must keep the text being typed.
    if (emittedValue.current === value) {
      emittedValue.current = null;
      return;
    }
    emittedValue.current = null;
    setText(formatDateInput(value, withTime));
    input.current?.setCustomValidity('');
  }, [value, withTime]);

  function valid(iso: string | null) {
    return iso !== null && (!min || iso >= min) && (!max || iso <= max);
  }

  function emit(iso: string) {
    if (iso === value) return;
    emittedValue.current = iso;
    onChange(iso);
  }

  const invalid = Boolean(text && !valid(parseDateInput(text, withTime)));
  useEffect(() => {
    input.current?.setCustomValidity(invalid ? 'Enter a valid date.' : '');
  }, [invalid]);

  return (
    <span className="formatted-date-control">
      <input
        {...props}
        ref={input}
        className={`date-input ${className}`}
        type="text"
        inputMode="numeric"
        autoComplete="off"
        dir="ltr"
        placeholder={withTime ? 'DD-MM-YYYY HH:mm' : 'DD-MM-YYYY'}
        maxLength={withTime ? 16 : 10}
        disabled={disabled}
        readOnly={readOnly}
        required={required}
        aria-invalid={invalid ? true : props['aria-invalid']}
        value={text}
        onChange={(event) => {
          const next = maskDateInput(event.target.value, withTime);
          setText(next);
          const iso = parseDateInput(next, withTime);
          event.currentTarget.setCustomValidity(next && !valid(iso) ? 'Enter a valid date.' : '');
          emit(iso && valid(iso) ? iso : '');
        }}
        onBlur={(event) => {
          if (invalid) event.currentTarget.reportValidity();
          onBlur?.(event);
        }}
      />
      <button
        className="formatted-date-control__calendar"
        type="button"
        disabled={disabled || readOnly}
        aria-label="Choose date"
        title="Choose date"
        onClick={() => {
          try {
            if (native.current?.showPicker) native.current.showPicker();
            else input.current?.focus();
          } catch {
            input.current?.focus();
          }
        }}
      >
        <svg
          viewBox="0 0 24 24"
          width="17"
          height="17"
          fill="none"
          stroke="currentColor"
          strokeWidth="1.7"
          aria-hidden="true"
        >
          <rect x="3" y="5" width="18" height="16" rx="2" />
          <path d="M16 3v4M8 3v4M3 10h18" />
        </svg>
      </button>
      <input
        className="formatted-date-control__native"
        ref={native}
        type={type}
        tabIndex={-1}
        aria-label="Native date picker"
        value={value}
        min={min}
        max={max}
        disabled={disabled || readOnly}
        onChange={(event) => {
          const next = event.target.value;
          setText(formatDateInput(next, withTime));
          input.current?.setCustomValidity('');
          emit(next && valid(next) ? next : '');
        }}
      />
    </span>
  );
}
