import { ActionButton } from '../shared/ui';
import { mediaUrl, type ImagePurpose } from './mediaApi';
import { ImageUploadField } from './ImageUploadField';

export function ImageGalleryUploadField({ token, purpose, values, onChange, label, maximum = 8 }: {
  token: string; purpose: ImagePurpose; values: string[]; onChange: (paths: string[]) => void; label: string; maximum?: number;
}) {
  return <section className="image-gallery-field">
    <strong>{label}</strong>
    <div className="image-gallery-field__items">{values.map((path, index) => <figure key={path}><img alt="" src={mediaUrl(path)} />{/* Repeated Remove buttons ko screen reader me distinguish karne ke liye item number label me dete hain. */}<ActionButton aria-label={`Remove ${label} ${index + 1}`} onClick={() => onChange(values.filter((value) => value !== path))} type="button">Remove</ActionButton></figure>)}</div>
    {values.length < maximum && <ImageUploadField label={`Add image (${values.length}/${maximum})`} onChange={(path) => path && onChange([...values, path])} purpose={purpose} token={token} value="" />}
  </section>;
}