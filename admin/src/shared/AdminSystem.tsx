import { useAdminLocaleContext } from "../app/LocaleContext";
import { InputControl, ActionButton, Icon } from "../shared/ui";
import {
  Children,
  cloneElement,
  createContext,
  isValidElement,
  type CSSProperties,
  type FormEvent,
  type PropsWithChildren,
  type ReactElement,
  type ReactNode,
  useContext,
} from "react";
import { PageHeader } from "./PageHeader";

export interface AdminPageProps extends PropsWithChildren {
  title: string;
  subtitle?: string;
  breadcrumbs?: string[];
  badge?: ReactNode;
  primaryAction?: ReactNode;
  secondaryActions?: ReactNode;
  className?: string;
}

export function AdminPage({
  title,
  subtitle,
  breadcrumbs,
  badge,
  primaryAction,
  secondaryActions,
  className = "",
  children,
}: AdminPageProps) {
  return (
    <section className={`admin-page ${className}`.trim()}>
      <PageHeader
        title={title}
        subtitle={subtitle}
        breadcrumbs={breadcrumbs}
        badge={badge}
        primaryAction={primaryAction}
        secondaryActions={secondaryActions}
      />
      {children}
    </section>
  );
}

export function AdminTopBar({
  searchValue,
  searchPlaceholder,
  onSearchChange,
  onSearchSubmit,
  leading,
  trailing,
}: {
  searchValue: string;
  searchPlaceholder: string;
  onSearchChange: (value: string) => void;
  onSearchSubmit: () => void;
  leading?: ReactNode;
  trailing?: ReactNode;
}) {
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    onSearchSubmit();
  }

  return (
    <header className="admin-topbar">
      <div className="admin-topbar__leading">{leading}</div>
      <form className="admin-topbar__search" onSubmit={submit} role="search">
        <svg aria-hidden="true" viewBox="0 0 24 24" width="18" height="18">
          <circle cx="11" cy="11" r="7" />
          <path d="m20 20-4-4" />
        </svg>
        <InputControl
          aria-label={searchPlaceholder}
          data-admin-search
          onChange={(event) => onSearchChange(event.target.value)}
          placeholder={searchPlaceholder}
          value={searchValue}
        />
        <kbd>Ctrl K</kbd>
      </form>
      <div className="admin-topbar__trailing">{trailing}</div>
    </header>
  );
}

export function PageTabs({
  label,
  children,
}: PropsWithChildren<{ label: string }>) {
  return (
    <nav
      aria-label={label}
      className="admin-tabs resource-workspace-tabs resource-workspace-tabs--standalone"
    >
      {children}
    </nav>
  );
}

export interface WorkspaceTabItem<T extends string> {
  id: T;
  label: ReactNode;
  disabled?: boolean;
}

export function ResourceWorkspaceHeader({
  avatar,
  title,
  subtitle,
  meta,
  actions,
}: {
  avatar?: ReactNode;
  title: ReactNode;
  subtitle?: ReactNode;
  meta?: ReactNode;
  actions?: ReactNode;
}) {
  return (
    <header className="resource-workspace-header">
      {avatar && (
        <div className="resource-workspace-header__avatar">{avatar}</div>
      )}
      <div className="resource-workspace-header__copy">
        <h2>{title}</h2>
        {subtitle && <p>{subtitle}</p>}
        {meta && <small>{meta}</small>}
      </div>
      {actions && (
        <div className="resource-workspace-header__actions">{actions}</div>
      )}
    </header>
  );
}

export function ResourceWorkspaceTabs<T extends string>({
  label,
  items,
  active,
  onChange,
}: {
  label: string;
  items: readonly WorkspaceTabItem<T>[];
  active: T;
  onChange: (tab: T) => void;
}) {
  return (
    <nav aria-label={label} className="resource-workspace-tabs" role="tablist">
      {items.map((item) => (
        <ActionButton
          aria-selected={active === item.id}
          className={`resource-workspace-tab ${active === item.id ? "is-active" : ""}`}
          disabled={item.disabled}
          key={item.id}
          onClick={() => onChange(item.id)}
          role="tab"
          type="button"
        >
          {item.label}
        </ActionButton>
      ))}
    </nav>
  );
}

export function FilterBar({
  children,
  summary,
}: PropsWithChildren<{ summary?: ReactNode }>) {
  return (
    <section className="admin-filter-bar">
      <div className="admin-filter-bar__controls">{children}</div>
      {summary && <div className="admin-filter-bar__summary">{summary}</div>}
    </section>
  );
}

export function FilterPill({
  children,
  active = false,
  onRemove,
  onClick,
}: PropsWithChildren<{
  active?: boolean;
  onRemove?: () => void;
  onClick?: () => void;
}>) {
  const { t } = useAdminLocaleContext();
  return (
    <span className={`admin-filter-pill ${active ? "is-active" : ""}`.trim()}>
      <ActionButton onClick={onClick} type="button">
        {children}
      </ActionButton>
      {onRemove && (
        <ActionButton
          aria-label={t('Remove filter')}
          className="admin-filter-pill__remove"
          onClick={onRemove}
          type="button"
        >
          <Icon name="close" size={14} />
        </ActionButton>
      )}
    </span>
  );
}

export type StatusTone =
  "neutral" | "success" | "warning" | "critical" | "info";

export function StatusBadge({
  children,
  tone = "neutral",
}: PropsWithChildren<{ tone?: StatusTone }>) {
  return (
    <span className={`admin-status-badge admin-status-badge--${tone}`}>
      {children}
    </span>
  );
}

export function MetricGrid({ children }: PropsWithChildren) {
  return <section className="admin-metric-grid">{children}</section>;
}

export function MetricCard({
  label,
  value,
  detail,
  tone = "neutral",
}: {
  label: ReactNode;
  value: ReactNode;
  detail?: ReactNode;
  tone?: StatusTone;
}) {
  return (
    <article className={`admin-metric-card admin-metric-card--${tone}`}>
      <small>{label}</small>
      <strong>{value}</strong>
      {detail && <span>{detail}</span>}
    </article>
  );
}

function findFirstIndexRow(
  children: ReactNode,
): ReactElement<{ children?: ReactNode }> | null {
  for (const child of Children.toArray(children)) {
    if (!isValidElement<{ children?: ReactNode }>(child)) continue;
    if (child.type === IndexRow) return child;

    const nestedRow = findFirstIndexRow(child.props.children);
    if (nestedRow) return nestedRow;
  }

  return null;
}

function getIndexAlignmentClass(cell: ReactNode): string {
  if (!isValidElement<{ className?: string }>(cell)) return "";

  const classes = new Set(
    (cell.props.className ?? "").split(/\s+/).filter(Boolean),
  );
  if (classes.has("is-numeric")) return "is-numeric";
  if (classes.has("is-centered") || classes.has("is-center"))
    return "is-centered";
  if (
    classes.has("is-actions") ||
    classes.has("admin-index__actions") ||
    classes.has("resource-index__actions") ||
    classes.has("row-actions")
  )
    return "is-actions";

  return "";
}

const IndexHeadersContext = createContext<ReactNode[]>([]);

export function IndexTable({
  ariaLabel,
  columns,
  headers,
  children,
  empty,
  className = "",
}: PropsWithChildren<{
  ariaLabel: string;
  columns: string;
  headers: ReactNode[];
  empty?: ReactNode;
  className?: string;
}>) {
  const style = { "--index-columns": columns } as CSSProperties;
  const hasRows = Children.count(children) > 0;
  const firstRow = findFirstIndexRow(children);
  const firstRowCells = firstRow
    ? Children.toArray(firstRow.props.children)
    : [];

  return (
    <section
      aria-label={ariaLabel}
      className={`admin-index ${className}`.trim()}
      style={style}
    >
      <div className="admin-index__header" role="row">
        {headers.map((header, index) => (
          <div
            className={
              getIndexAlignmentClass(firstRowCells[index]) || undefined
            }
            key={index}
            role="columnheader"
          >
            {header}
          </div>
        ))}
      </div>
      <IndexHeadersContext.Provider value={headers}>
        <div className="admin-index__body" role="rowgroup">
          {hasRows ? children : <div className="admin-index__empty">{empty}</div>}
        </div>
      </IndexHeadersContext.Provider>
    </section>
  );
}

export function IndexRow({
  children,
  onClick,
  className = "",
}: PropsWithChildren<{ onClick?: () => void; className?: string }>) {
  const headers = useContext(IndexHeadersContext);
  const labelledChildren = Children.map(children, (child, index) => {
    if (!isValidElement<{ mobileLabel?: ReactNode }>(child) || child.type !== IndexCell) return child;
    return cloneElement(child, { mobileLabel: child.props.mobileLabel ?? headers[index] });
  });

  return (
    <div
      className={`admin-index__row ${onClick ? "is-clickable" : ""} ${className}`.trim()}
      onClick={onClick}
      onKeyDown={
        onClick
          ? (event) => {
              if (event.key === "Enter" || event.key === " ") onClick();
            }
          : undefined
      }
      role="row"
      tabIndex={onClick ? 0 : undefined}
    >
      {labelledChildren}
    </div>
  );
}

export function IndexCell({
  children,
  className = "",
  mobileLabel,
}: PropsWithChildren<{ className?: string; mobileLabel?: ReactNode }>) {
  const dataLabel = typeof mobileLabel === "string" || typeof mobileLabel === "number"
    ? String(mobileLabel)
    : undefined;
  return (
    <div className={`admin-index__cell ${className}`.trim()} data-label={dataLabel} role="cell">
      {children}
    </div>
  );
}

export function FormLayout({
  main,
  aside,
  className = "",
}: {
  main: ReactNode;
  aside?: ReactNode;
  className?: string;
}) {
  return (
    <div
      className={`admin-form-layout ${aside ? "has-aside" : ""} ${className}`.trim()}
    >
      <div className="admin-form-layout__main">{main}</div>
      {aside && <aside className="admin-form-layout__aside">{aside}</aside>}
    </div>
  );
}

export function FormCard({
  title,
  description,
  children,
  className = "",
}: PropsWithChildren<{
  title: string;
  description?: string;
  className?: string;
}>) {
  return (
    <section className={`admin-form-card ${className}`.trim()}>
      <header className="admin-form-card__header">
        <h2>{title}</h2>
        {description && <p>{description}</p>}
      </header>
      <div className="admin-form-card__body">{children}</div>
    </section>
  );
}

export function SaveBar({
  message,
  primaryAction,
  secondaryActions,
  visible = true,
}: {
  message?: ReactNode;
  primaryAction: ReactNode;
  secondaryActions?: ReactNode;
  visible?: boolean;
}) {
  const { t } = useAdminLocaleContext();
  if (!visible) return null;

  return (
    <div className="admin-save-bar" role="region" aria-label={t('Form actions')}>
      <div className="admin-save-bar__message">{message}</div>
      <div className="admin-save-bar__actions">
        {secondaryActions}
        {primaryAction}
      </div>
    </div>
  );
}
