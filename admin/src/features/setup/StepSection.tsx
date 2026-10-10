import type { ReactNode } from 'react';

export function StepSection({
  number,
  title,
  description,
  titleId,
  children,
}: {
  number: string;
  title: string;
  description: string;
  titleId: string;
  children: ReactNode;
}) {
  return (
    <section className="setup-wizard__stage" aria-labelledby={titleId}>
      <div className="form-section__heading setup-wizard__stage-heading">
        <span>{number}</span>
        <div>
          <h3 id={titleId}>{title}</h3>
          <p>{description}</p>
        </div>
      </div>
      {children}
    </section>
  );
}
