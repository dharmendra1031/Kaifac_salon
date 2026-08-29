import { InputControl, ActionButton } from '../shared/ui';
import { useRef, useState } from 'react';
import { uploadImage, mediaUrl, type ImagePurpose } from './mediaApi';

export function ImageUploadField({ token, purpose, value, onChange, label = 'Image' }: {
  token: string;
  purpose: ImagePurpose;
  value: string;
  onChange: (path: string) => void;
  label?: string;
}) {
  const input = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function select(file?: File) {
    if (!file || busy) return;
    setBusy(true);
    setError('');
    try {
      onChange((await uploadImage(token, file, purpose)).path);
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Image upload failed.');
    } finally {
      setBusy(false);
      if (input.current) input.current.value = '';
    }
  }

  return <section className="image-upload-field">
    <div aria-label={`Choose ${label}`} className="image-upload-field__preview" onClick={() => input.current?.click()} onKeyDown={(event) => { if (event.key === 'Enter' || event.key === ' ') input.current?.click(); }} role="button" tabIndex={0}>{value ? <img alt={label} src={mediaUrl(value)} /> : <span aria-hidden="true">+</span>}</div>
    <div>
      <strong>{label}</strong>
      <small>JPEG, PNG or WebP - maximum 5 MB</small>
      {error && <small className="field-error">{error}</small>}
      <div className="image-upload-field__actions">
        <ActionButton disabled={busy} onClick={() => input.current?.click()} type="button">{busy ? 'Uploading...' : value ? 'Change image' : 'Upload image'}</ActionButton>
        {value && <ActionButton disabled={busy} onClick={() => onChange('')} type="button">Remove</ActionButton>}
      </div>
    </div>
    <InputControl accept="image/jpeg,image/png,image/webp" hidden onChange={(event) => void select(event.target.files?.[0])} ref={input} type="file" />
  </section>;
}
