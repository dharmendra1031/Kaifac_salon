# Customer Home Design QA

- Reference: `../../.artifacts/customer-home-concept/customer-home-screen-v1.png`
- Physical-device capture: `../../.artifacts/customer-home-concept/customer-home-implemented-final.png`
- Viewport: CPH2381, Android 14, portrait
- State compared: guest home with live branch and catalog data

## Comparison

- Header, branch selector, search, warm salon hero, booking CTA, category shortcuts
  and popular-service cards follow the selected reference hierarchy.
- Generated hero artwork is placed as a real bundled asset and crops correctly at
  the mobile viewport.
- Live catalog names, durations, prices and branch selection replace mock business
  content.
- Authenticated-only appointment, loyalty, benefits and offers sections remain
  conditional and use their existing API controllers.
- Primary search, branch selection, sign-in, notification, booking, benefit, offer
  and service actions are interactive.
- Quality benchmark: `dharmendra1031/Quality-Restaurant`, customer Home. The
  benchmark's 28px cards, restrained icon color, responsive labels and floating
  navigation were reviewed. The salon Home now uses the same level of consistent
  icon treatment and a bounded floating navigation surface while retaining its
  own teal/cream brand and four established destinations.

## Issues and resolution

- P1: popular-service cards overflowed by 11 pixels on the physical device.
  Resolved by increasing the horizontal card viewport height; targeted responsive
  tests and the second physical-device capture show no overflow.
- P3: the app keeps its established four-destination bottom navigation instead of
  introducing a new duplicate Services destination solely for visual matching.

## Verification

- `flutter analyze`: passed with no issues.
- Flutter full suite: 19/19 passed before final density adjustment.
- Targeted shell/responsive suite after adjustment: 3/3 passed.
- Android debug APK: built successfully.
- Physical-device install and launch: passed.

final result: passed
