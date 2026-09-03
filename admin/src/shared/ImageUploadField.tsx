import { useAdminLocaleContext } from '../app/LocaleContext';
import { InputControl, ActionButton } from '../shared/ui';
import { useRef, useState } from 'react';
import { uploadImage, mediaUrl, type ImagePurpose } from './mediaApi';

const MAX_IMAGE_BYTES = 5 * 1024 * 1024;
const ALLOWED_IMAGE_TYPES = new Set(['image/jpeg', 'image/png', 'image/webp']);

export function ImageUploadField({
  token,
  purpose,
  value,
  onChange,
  label,
}: {
  token: string;
  purpose: ImagePurpose;
  value: string;
  onChange: (path: string) => void;
  label?: string;
}) {
  const { t } = useAdminLocaleContext();
  const visibleLabel = label ?? t('Image');
  const input = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function select(file?: File) {
    if (!file || busy) return;

    // Browser se galat type/oversize file ko upload request se pehle rok dete hain; server validation phir bhi final authority rahegi.
    if (!ALLOWED_IMAGE_TYPES.has(file.type)) {
      setError(t('Only JPEG, PNG or WebP images are allowed.'));
      if (input.current) input.current.value = '';
      return;
    }
    if (file.size > MAX_IMAGE_BYTES) {
      setError(t('Image must be 5 MB or smaller.'));
      if (input.current) input.current.value = '';
      return;
    }

    setBusy(true);
    setError('');
    try {
      onChange((await uploadImage(token, file, purpose)).path);
    } catch (reason) {
      setError(reason instanceof Error ? t(reason.message) : t('Image upload failed.'));
    } finally {
      setBusy(false);
      if (input.current) input.current.value = '';
    }
  }

  return (
    <section className="image-upload-field">
      <div
        aria-label={t('Choose {label}', { label: visibleLabel })}
        className="image-upload-field__preview"
        onClick={() => input.current?.click()}
        onKeyDown={(event) => {
          if (event.key === 'Enter' || event.key === ' ') input.current?.click();
        }}
        role="button"
        tabIndex={0}
      >
        {value ? (
          <img alt={visibleLabel} src={mediaUrl(value)} />
        ) : (
          <span aria-hidden="true">+</span>
        )}
      </div>
      <div>
        <strong>{visibleLabel}</strong>
        <small>{t('JPEG, PNG or WebP - maximum 5 MB')}</small>
        {/* Upload validation ka error turant announce ho, isliye visual message ko alert semantics dete hain. */}
        {error && (
          <small className="field-error" role="alert">
            {error}
          </small>
        )}
        <div className="image-upload-field__actions">
          <ActionButton disabled={busy} onClick={() => input.current?.click()} type="button">
            {busy ? t('Uploading...') : value ? t('Change image') : t('Upload image')}
          </ActionButton>
          {value && (
            <ActionButton disabled={busy} onClick={() => onChange('')} type="button">
              {t('Remove')}
            </ActionButton>
          )}
        </div>
      </div>
      <InputControl
        accept="image/jpeg,image/png,image/webp"
        hidden
        onChange={(event) => void select(event.target.files?.[0])}
        ref={input}
        type="file"
      />
    </section>
  );
}
