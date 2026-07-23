import type { PropsWithChildren, ReactNode } from 'react';
import { BrandMark, Icon } from './ui';

interface AuthLayoutProps extends PropsWithChildren {
  eyebrow: string;
  title: string;
  description: string;
  wide?: boolean;
  headerAction?: ReactNode;
  points?: readonly {
    icon: string;
    title: string;
    description: string;
  }[];
}

export function AuthLayout({
  eyebrow,
  title,
  description,
  wide = false,
  headerAction,
  children,
}: AuthLayoutProps) {
  return (
    <main className="auth-shell">
      <section className={`auth-card ${wide ? 'auth-card--wide' : ''}`.trim()}>
        <header className="auth-card__header">
          <div className="auth-card__brand-row">
            <BrandMark compact />
            {headerAction}
          </div>
          <div className="auth-card__title-row">
            <span className="auth-card__icon"><Icon name="shield" size={20} /></span>
            <div>
              <span className="eyebrow">{eyebrow}</span>
              <h1>{title}</h1>
              <p>{description}</p>
            </div>
          </div>
        </header>
        <div className="auth-card__body">
          {children}
        </div>
        <footer className="auth-card__footer">
          <span className="status-dot" />
          <span>Secure salon workspace</span>
        </footer>
      </section>
    </main>
  );
}
