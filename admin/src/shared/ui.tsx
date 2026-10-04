import type {
  ButtonHTMLAttributes,
  SelectHTMLAttributes,
  TextareaHTMLAttributes,
  InputHTMLAttributes,
  PropsWithChildren,
  ReactNode,
} from 'react';
//import { forwardRef, useEffect, useState } from 'react';
import { forwardRef } from 'react';
import { useAdminLocaleContext } from '../app/LocaleContext';

const logoUrl = '/salon-logo.png';

export type IconName =
  | 'alert'
  | 'arrow'
  | 'branch'
  | 'building'
  | 'calendar'
  | 'check'
  | 'chevronDown'
  | 'close'
  | 'customers'
  | 'dashboard'
  | 'eye'
  | 'eyeOff'
  | 'globe'
  | 'lock'
  | 'logout'
  | 'mail'
  | 'map'
  | 'menu'
  | 'phone'
  | 'reports'
  | 'services'
  | 'settings'
  | 'shield'
  | 'sparkles'
  | 'user';

interface IconProps {
  name: IconName;
  size?: number;
  className?: string;
}

export function Icon({ name, size = 20, className }: IconProps) {
  const paths: Record<IconName, ReactNode> = {
    alert: (
      <>
        <circle cx="12" cy="12" r="9" />
        <path d="M12 8v5" />
        <path d="M12 16h.01" />
      </>
    ),
    arrow: (
      <>
        <path d="M5 12h14" />
        <path d="m14 7 5 5-5 5" />
      </>
    ),
    branch: (
      <>
        <circle cx="6" cy="5" r="2" />
        <circle cx="18" cy="19" r="2" />
        <circle cx="6" cy="19" r="2" />
        <path d="M6 7v10" />
        <path d="M8 7h4a6 6 0 0 1 6 6v4" />
      </>
    ),
    building: (
      <>
        <path d="M4 21V5a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v16" />
        <path d="M17 9h2a2 2 0 0 1 2 2v10" />
        <path d="M8 7h5M8 11h5M8 15h5M8 19h5" />
      </>
    ),
    calendar: (
      <>
        <rect x="3" y="5" width="18" height="16" rx="2" />
        <path d="M16 3v4M8 3v4M3 10h18" />
        <path d="M8 14h.01M12 14h.01M16 14h.01M8 18h.01M12 18h.01" />
      </>
    ),
    check: (
      <>
        <circle cx="12" cy="12" r="9" />
        <path d="m8 12 2.5 2.5L16 9" />
      </>
    ),
    chevronDown: (
      <>
        <path d="m6 9 6 6 6-6" />
      </>
    ),
    close: (
      <>
        <path d="m6 6 12 12M18 6 6 18" />
      </>
    ),
    customers: (
      <>
        <path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" />
        <circle cx="9" cy="7" r="4" />
        <path d="M22 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75" />
      </>
    ),
    dashboard: (
      <>
        <rect x="3" y="3" width="7" height="7" rx="2" />
        <rect x="14" y="3" width="7" height="7" rx="2" />
        <rect x="3" y="14" width="7" height="7" rx="2" />
        <rect x="14" y="14" width="7" height="7" rx="2" />
      </>
    ),
    eye: (
      <>
        <path d="M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6S2 12 2 12Z" />
        <circle cx="12" cy="12" r="3" />
      </>
    ),
    eyeOff: (
      <>
        <path d="m3 3 18 18" />
        <path d="M10.6 10.6a2 2 0 0 0 2.8 2.8" />
        <path d="M9.8 4.2A10.8 10.8 0 0 1 12 4c6.5 0 10 8 10 8a18 18 0 0 1-2.2 3.2M6.6 6.6C3.6 8.4 2 12 2 12s3.5 8 10 8a10.8 10.8 0 0 0 4.2-.8" />
      </>
    ),
    globe: (
      <>
        <circle cx="12" cy="12" r="9" />
        <path d="M3 12h18M12 3a14 14 0 0 1 0 18M12 3a14 14 0 0 0 0 18" />
      </>
    ),
    lock: (
      <>
        <rect x="4" y="10" width="16" height="11" rx="2" />
        <path d="M8 10V7a4 4 0 0 1 8 0v3M12 14v3" />
      </>
    ),
    logout: (
      <>
        <path d="M10 17l5-5-5-5M15 12H3" />
        <path d="M14 3h5a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2h-5" />
      </>
    ),
    mail: (
      <>
        <rect x="3" y="5" width="18" height="14" rx="2" />
        <path d="m3 7 9 6 9-6" />
      </>
    ),
    map: (
      <>
        <path d="M20 10c0 5-8 11-8 11S4 15 4 10a8 8 0 1 1 16 0Z" />
        <circle cx="12" cy="10" r="2.5" />
      </>
    ),
    menu: (
      <>
        <path d="M4 7h16M4 12h16M4 17h16" />
      </>
    ),
    phone: (
      <>
        <path d="M22 16.9v3a2 2 0 0 1-2.2 2 19.8 19.8 0 0 1-8.6-3.1 19.5 19.5 0 0 1-6-6A19.8 19.8 0 0 1 2.1 4.2 2 2 0 0 1 4.1 2h3a2 2 0 0 1 2 1.7c.1 1 .4 2 .7 2.9a2 2 0 0 1-.5 2.1L8 10a16 16 0 0 0 6 6l1.3-1.3a2 2 0 0 1 2.1-.5c.9.3 1.9.6 2.9.7a2 2 0 0 1 1.7 2Z" />
      </>
    ),
    reports: (
      <>
        <path d="M4 19V9M10 19V5M16 19v-7M22 19H2" />
      </>
    ),
    services: (
      <>
        <path d="m14.7 6.3 3-3a2.1 2.1 0 0 1 3 3l-3 3" />
        <path d="m9.3 17.7-3 3a2.1 2.1 0 0 1-3-3l3-3" />
        <path d="m8 8 8 8M5 3l16 16" />
      </>
    ),
    settings: (
      <>
        <circle cx="12" cy="12" r="3" />
        <path d="M19.4 15a1.7 1.7 0 0 0 .3 1.9l.1.1-2.8 2.8-.1-.1a1.7 1.7 0 0 0-1.9-.3 1.7 1.7 0 0 0-1 1.6V21h-4v-.1A1.7 1.7 0 0 0 9 19.4a1.7 1.7 0 0 0-1.9.3l-.1.1L4.2 17l.1-.1a1.7 1.7 0 0 0 .3-1.9 1.7 1.7 0 0 0-1.6-1H3v-4h.1A1.7 1.7 0 0 0 4.6 9a1.7 1.7 0 0 0-.3-1.9L4.2 7 7 4.2l.1.1A1.7 1.7 0 0 0 9 4.6 1.7 1.7 0 0 0 10 3.1V3h4v.1A1.7 1.7 0 0 0 15 4.6a1.7 1.7 0 0 0 1.9-.3l.1-.1L19.8 7l-.1.1a1.7 1.7 0 0 0-.3 1.9 1.7 1.7 0 0 0 1.6 1h.1v4H21a1.7 1.7 0 0 0-1.6 1Z" />
      </>
    ),
    shield: (
      <>
        <path d="M12 22s8-3.5 8-10V5l-8-3-8 3v7c0 6.5 8 10 8 10Z" />
        <path d="m9 12 2 2 4-5" />
      </>
    ),
    sparkles: (
      <>
        <path d="m12 3-1.3 3.7L7 8l3.7 1.3L12 13l1.3-3.7L17 8l-3.7-1.3L12 3Z" />
        <path d="m5 14-.8 2.2L2 17l2.2.8L5 20l.8-2.2L8 17l-2.2-.8L5 14ZM19 14l-.8 2.2L16 17l2.2.8L19 20l.8-2.2L22 17l-2.2-.8L19 14Z" />
      </>
    ),
    user: (
      <>
        <circle cx="12" cy="8" r="4" />
        <path d="M4 21a8 8 0 0 1 16 0" />
      </>
    ),
  };

  return (
    <svg
      aria-hidden="true"
      className={className}
      fill="none"
      height={size}
      viewBox="0 0 24 24"
      width={size}
      stroke="currentColor"
      strokeLinecap="round"
      strokeLinejoin="round"
      strokeWidth="1.8"
    >
      {paths[name]}
    </svg>
  );
}

export function BrandMark({ compact = false }: { compact?: boolean }) {
  const { t } = useAdminLocaleContext();
  return (
    <div className={`brand-mark ${compact ? 'brand-mark--compact' : ''}`} data-salon-brand>
      <img className="brand-mark__symbol" src={logoUrl} alt="Salon" data-brand-logo />
      <span className="brand-mark__text">
        <strong data-brand-name>Salon</strong>
        {!compact && <small data-brand-subtitle>{t('Salon Admin')}</small>}
      </span>
    </div>
  );
}

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: 'primary' | 'secondary' | 'ghost' | 'danger';
  isLoading?: boolean;
  leadingIcon?: IconName;
  trailingIcon?: IconName;
}

export function Button({
  children,
  className = '',
  variant = 'primary',
  isLoading = false,
  leadingIcon,
  trailingIcon,
  type = 'button',
  disabled,
  ...props
}: ButtonProps) {
  return (
    <button
      aria-busy={isLoading || undefined}
      className={`button button--${variant} ${isLoading ? 'button--loading' : ''} ${className}`}
      disabled={disabled || isLoading}
      type={type}
      {...props}
    >
      {isLoading ? (
        <span className="spinner" />
      ) : (
        leadingIcon && <Icon name={leadingIcon} size={18} />
      )}
      <span>{children}</span>
      {!isLoading && trailingIcon && <Icon name={trailingIcon} size={18} />}
    </button>
  );
}

interface FieldProps extends PropsWithChildren {
  label: string;
  htmlFor: string;
  hint?: string;
  error?: string;
  optional?: boolean;
}

export function Field({ label, htmlFor, hint, error, optional, children }: FieldProps) {
  const { t } = useAdminLocaleContext();
  return (
    <div className="field">
      <label className="field__label" htmlFor={htmlFor}>
        <span>{label}</span>
        {optional && <small>{t('Optional')}</small>}
      </label>
      {children}
      {(error || hint) && (
        <span className={`field__message ${error ? 'field__message--error' : ''}`}>
          {error || hint}
        </span>
      )}
    </div>
  );
}

interface TextInputProps extends InputHTMLAttributes<HTMLInputElement> {
  icon?: IconName;
  action?: ReactNode;
}

export function TextInput({ icon, action, className = '', ...props }: TextInputProps) {
  const control =
    props.type === 'date' ? (
      <DateInput className="input-shell__input" {...props} />
    ) : (
      <input className="input-shell__input" {...props} />
    );

  return (
    <span
      className={`input-shell${icon ? ' input-shell--with-icon' : ''}${action ? ' input-shell--with-action' : ''}${className ? ` ${className}` : ''}`}
    >
      {icon && <Icon className="input-shell__icon" name={icon} size={18} />}
      {control}
      {action && <span className="input-shell__action">{action}</span>}
    </span>
  );
}

//function isoToDisplayDate(value: unknown): string {
//  if (typeof value !== 'string' || !/^\d{4}-\d{2}-\d{2}$/.test(value)) return '';
//  const [year, month, day] = value.split('-');
//  return `${day}/${month}/${year}`;
//}

//function displayToIsoDate(value: string): string | null {
//  const match = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(value);
//  if (!match) return null;
//  const [, day, month, year] = match;
//  const date = new Date(Date.UTC(Number(year), Number(month) - 1, Number(day)));
//  if (
//    date.getUTCFullYear() !== Number(year) ||
//    date.getUTCMonth() !== Number(month) - 1 ||
//    date.getUTCDate() !== Number(day)
//  )
//    return null;
//  return `${year}-${month}-${day}`;
//}

//function maskDisplayDate(value: string): string {
//  const digits = value.replace(/\D/g, '').slice(0, 8);
//  if (digits.length <= 2) return digits;
//  if (digits.length <= 4) return `${digits.slice(0, 2)}/${digits.slice(2)}`;
//  return `${digits.slice(0, 2)}/${digits.slice(2, 4)}/${digits.slice(4)}`;
//}

//function dateChangeEvent(
//  event: React.ChangeEvent<HTMLInputElement>,
//  value: string,
//): React.ChangeEvent<HTMLInputElement> {
//  const control = new Proxy(event.currentTarget, {
//    get(target, property, receiver) {
//      return property === 'value' ? value : Reflect.get(target, property, receiver);
//    },
//  });
//  return new Proxy(event, {
//    get(target, property, receiver) {
//      return property === 'target' || property === 'currentTarget'
//        ? control
//        : Reflect.get(target, property, receiver);
//    },
//  });
//}

//const DateInput = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement>>(
//  function DateInput(
//    { value, defaultValue, onChange, onBlur, min, max, className = '', ...props },
//    ref,
//  ) {
//    const { t } = useAdminLocaleContext();
//    const externalValue = value ?? defaultValue ?? '';
//    const [displayValue, setDisplayValue] = useState(() => isoToDisplayDate(externalValue));

//    useEffect(() => {
//      setDisplayValue(isoToDisplayDate(externalValue));
//    }, [externalValue]);

//    return (
//      <input
//        {...props}
//        ref={ref}
//        className={`date-input ${className}`}
//        inputMode="numeric"
//        maxLength={10}
//        pattern="[0-9]{2}/[0-9]{2}/[0-9]{4}"
//        placeholder="DD/MM/YYYY"
//        type="text"
//        value={displayValue}
//        onChange={(event) => {
//          const nextDisplay = maskDisplayDate(event.target.value);
//          const nextIso = displayToIsoDate(nextDisplay);
//          setDisplayValue(nextDisplay);
//          event.currentTarget.setCustomValidity('');
//          if (nextDisplay === '') onChange?.(dateChangeEvent(event, ''));
//          else if (
//            nextIso &&
//            (!min || nextIso >= String(min)) &&
//            (!max || nextIso <= String(max))
//          ) {
//            onChange?.(dateChangeEvent(event, nextIso));
//          }
//        }}
//        onBlur={(event) => {
//          const iso = displayToIsoDate(displayValue);
//          const outsideRange = Boolean(
//            iso && ((min && iso < String(min)) || (max && iso > String(max))),
//          );
//          event.currentTarget.setCustomValidity(
//            displayValue && (!iso || outsideRange)
//              ? t('Enter a valid date in DD/MM/YYYY format.')
//              : '',
//          );
//          onBlur?.(event);
//        }}
//      />
//    );
//  },
//);

const DateInput = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement>>(
  function DateInput({ className = '', ...props }, ref) {
    return (
      <input
        {...props}
        ref={ref}
        className={`date-input ${className}`}
        lang="en-GB"
        type="date"
      />
    );
  },
);

export const InputControl = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement>>(
  function InputControl(props, ref) {
    return props.type === 'date' ? (
      <DateInput ref={ref} {...props} />
    ) : (
      <input ref={ref} {...props} />
    );
  },
);

export function ActionButton(props: ButtonProps) {
  const { className, variant, isLoading, leadingIcon, trailingIcon, ...nativeProps } = props;
  const isCustomControl =
    Boolean(className) || nativeProps.role === 'tab' || nativeProps['aria-selected'] !== undefined;
  if (!isCustomControl || variant || isLoading || leadingIcon || trailingIcon)
    return <Button {...props} />;
  const { type = 'button', ...rest } = nativeProps;
  return <button className={className} type={type} {...rest} />;
}

export interface SelectInputProps extends SelectHTMLAttributes<HTMLSelectElement> {
  children: ReactNode;
}

export function SelectInput({ className = '', children, ...props }: SelectInputProps) {
  return (
    <span className={`select-shell ${className}`}>
      <select className="select-shell__control" {...props}>
        {children}
      </select>
      <Icon className="select-shell__chevron" name="chevronDown" size={16} />
    </span>
  );
}

export function TextAreaInput({
  className = '',
  ...props
}: TextareaHTMLAttributes<HTMLTextAreaElement>) {
  return <textarea className={`textarea-input ${className}`} {...props} />;
}

interface ChoiceInputProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'type'> {
  label?: ReactNode;
  type?: 'checkbox' | 'radio';
}

export function ChoiceInput({
  className = '',
  label,
  type = 'checkbox',
  ...props
}: ChoiceInputProps) {
  return (
    <label className={`choice-input ${className}`}>
      <input type={type} {...props} />
      <span className="choice-input__indicator" />
      {label != null && <span className="choice-input__label">{label}</span>}
    </label>
  );
}

export function ToggleInput({ className = '', label, ...props }: Omit<ChoiceInputProps, 'type'>) {
  return (
    <label className={`toggle-input ${className}`}>
      <input type="checkbox" {...props} />
      <span className="toggle-input__track" />
      {label != null && <span className="toggle-input__label">{label}</span>}
    </label>
  );
}

export function IconButton({
  icon,
  label,
  className = '',
  variant = 'ghost',
  ...props
}: Omit<ButtonProps, 'children' | 'leadingIcon'> & {
  icon: IconName;
  label: string;
}) {
  return (
    <Button aria-label={label} className={`icon-button ${className}`} variant={variant} {...props}>
      <Icon name={icon} size={18} />
    </Button>
  );
}

export function InlineAlert({
  title,
  message,
  tone = 'error',
}: {
  title: string;
  message: string;
  tone?: 'error' | 'success' | 'info';
}) {
  return (
    <div className={`alert alert--${tone}`} role={tone === 'error' ? 'alert' : 'status'}>
      <span className="alert__icon">
        <Icon name={tone === 'success' ? 'check' : 'alert'} size={19} />
      </span>
      <span>
        <strong>{title}</strong>
        <small>{message}</small>
      </span>
    </div>
  );
}

export function PageLoader({ label }: { label?: string }) {
  const { t } = useAdminLocaleContext();
  const visibleLabel = label ?? t('Preparing your workspace');
  return (
    <div className="page-loader">
      <BrandMark />
      <span className="loader-ring" />
      <p>{visibleLabel}</p>
    </div>
  );
}

interface AuthLayoutProps extends PropsWithChildren {
  eyebrow: string;
  title: string;
  description: string;
  points: Array<{ icon: IconName; title: string; description: string }>;
}

export function AuthLayout({ eyebrow, title, description, points, children }: AuthLayoutProps) {
  const { t } = useAdminLocaleContext();
  return (
    <main className="auth-layout">
      <section className="auth-layout__brand-panel">
        <div className="brand-panel__grid" />
        <div className="brand-panel__glow brand-panel__glow--one" />
        <div className="brand-panel__glow brand-panel__glow--two" />
        <div className="brand-panel__content">
          <div className="auth-brand-token" aria-label="Salon">
            K
          </div>
          <div className="brand-panel__headline">
            <span className="eyebrow eyebrow--light">{eyebrow}</span>
            <h1>{title}</h1>
            <p>{description}</p>
          </div>
          <div className="brand-panel__points">
            {points.map((point) => (
              <article key={point.title} className="brand-point">
                <span>
                  <Icon name={point.icon} size={20} />
                </span>
                <div>
                  <strong>{point.title}</strong>
                  <p>{point.description}</p>
                </div>
              </article>
            ))}
          </div>
          <p className="brand-panel__footer">{t('Secure | Country-aware | Branch-ready')}</p>
          <div className="brand-panel__powered-by" aria-label="Powered by Keifac">
            <span>POWERED BY</span>
            <img src="/keifac-logo.png" alt="Keifac" />
          </div>
        </div>
      </section>
      <section className="auth-layout__form-panel">{children}</section>
    </main>
  );
}
