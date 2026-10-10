import { useLocale } from '../../app/LocaleProvider';
import { Icon } from '../../shared/ui';
import { setupSteps } from './setupConfig';
import type { SetupStep } from './setupTypes';

export function SetupStepper({ currentStep }: { currentStep: SetupStep }) {
  const { t } = useLocale();
  return (
    <div className="setup-stepper" aria-label={t('Initial setup progress')}>
      {setupSteps.map((step, index) => {
        const stepIndex = index as SetupStep;
        const isActive = stepIndex === currentStep;
        const isComplete = stepIndex < currentStep;

        return (
          <div
            aria-current={isActive ? 'step' : undefined}
            className={`setup-stepper__item ${isActive ? 'is-active' : ''} ${isComplete ? 'is-complete' : ''}`}
            key={step.number}
          >
            <span className="setup-stepper__number">
              {isComplete ? <Icon name="check" size={17} /> : step.number}
            </span>
            <span className="setup-stepper__copy">
              <strong>{t(step.title)}</strong>
              <small>{t(step.caption)}</small>
            </span>
          </div>
        );
      })}
    </div>
  );
}
