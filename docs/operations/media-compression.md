# Salon image compression

The existing authenticated `POST /api/media/images` endpoint now saves still photographs
as WebP, up to 1600 pixels on the longest side, quality 82. The returned path,
length and MIME type describe the stored file, and quotas count stored bytes.
JPEG/PNG salon logos remain JPEG/PNG (up to 1200 pixels) because the RDLC logo
loader does not support WebP. Transparent PNG/WebP pixels and phone orientation
are preserved. Invalid, oversized, or animated images are rejected; the existing
5 MB request limit and permission/rate/file-count checks remain in place.

## Existing photos — maintenance only

Run separately for each deployed site (Burhan and Shams). Back up its database
and `wwwroot/uploads` first. Use its own published folder and site's own .env.
Stop the site's app pool/other writes before applying. Do not run against an
unverified database. Confirm the correct salon id from that site's database.

Preview (read-only, no files or rows changed):

```powershell
dotnet Salon.Api.dll --compress-existing-images --expected-database=YourDatabase --salon-id=1
```

After verifying the preview and backup, apply:

```powershell
dotnet Salon.Api.dll --compress-existing-images --expected-database=YourDatabase --salon-id=1 --apply
```

Converts local JPEG/PNG URLs from product main/gallery, branch cover/gallery,
service, employee, customer, user, package, membership and notification
template records. Already-WebP links are unchanged; external, missing,
unsupported and logo files are skipped. Only existing uploaded photo references
are updated, in a single database save after the new files have been written.
Old file names and bytes are retained for compatibility and rollback.
Test POS/Admin images and the PDF logo after restarting each site. Check a
new .webp URL returns HTTP 200 with Content-Type image/webp. Do not remove old
files until all historic references and the backup have been independently
verified; retained originals continue to consume the existing storage quota.
