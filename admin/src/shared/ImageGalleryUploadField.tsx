import { ActionButton } from '../shared/ui';
import { mediaUrl, type ImagePurpose } from './mediaApi';
import { ImageUploadField } from './ImageUploadField';

export function ImageGalleryUploadField({ token, purpose, values, onChange, label, maximum = 8 }: {
  token: string; purpose: ImagePurpose; values: string[]; onChange: (paths: string[]) => void; label: string; maximum?: number;
}) {
  return <section className="image-gallery-field">
    <strong>{label}</strong>
    <div className="image-gallery-field__items">{values.map((path) => <figure key={path}><img alt="" src={mediaUrl(path)} /><ActionButton onClick={() => onChange(values.filter((value) => value !== path))} type="button">Remove</ActionButton></figure>)}</div>
    {values.length < maximum && <ImageUploadField label={`Add image (${values.length}/${maximum})`} onChange={(path) => path && onChange([...values, path])} purpose={purpose} token={token} value="" />}
  </section>;
}
