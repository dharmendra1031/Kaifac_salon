**Comparison Target**

- Source visual truth: user-provided Admin login screenshot in this conversation (1920 x 1080 browser capture).
- Implementations: `design-qa-admin.png` and `design-qa-pos.png` (1920 x 897 page captures).
- CSS viewport: 1920 x 897 at desktop density; no density resampling was required for the app content.
- State: unauthenticated Admin login and unauthenticated POS login.

**Full-view Comparison Evidence**

- The Admin split-panel composition, form position, feature grid, footer hierarchy, and responsive frame remain unchanged.
- The left panel is intentionally lighter per the follow-up requirement while preserving white-text contrast and the existing blue visual language.
- Both pages have no horizontal or vertical document overflow at the tested viewport.

**Focused Region Comparison Evidence**

- Burhan logo: increased from 72 x 72 to 104 x 109 CSS pixels, uses `contain`, preserves its near-square source ratio, and no longer appears compressed inside an oversized white tile.
- Admin attribution: centered beneath `Secure | Country-aware | Branch-ready` in a 40px translucent pill.
- POS attribution: centered inside the login card in a 40px light pill; the global corner badge is hidden only on the POS login page and remains available elsewhere.

**Findings**

- No actionable P0, P1, or P2 visual differences remain for the requested logo, panel color, and attribution scope.
- Typography: existing family, hierarchy, weights, wrapping, and small-label tracking remain consistent.
- Spacing/layout: logo-to-heading rhythm is balanced; footer and attribution are centered with no clipping.
- Colors/tokens: lighter ocean-blue gradient retains sufficient foreground contrast; attribution treatments match their light/dark surfaces.
- Image quality: supplied Burhan and Keifac raster assets render sharply at their displayed sizes without stretching or crop loss.
- Copy/content: `SALOON BURHAN`, `POWERED BY`, and Keifac branding are intact.

**Comparison History**

- Earlier P2: Burhan logo was visually too small (72 x 72) and looked compressed. Fixed with a proportional 104 x 109 contained treatment; post-fix browser evidence shows the complete mark clearly.
- Earlier P2: POS attribution was detached at the viewport corner on login. Fixed by moving the login-state attribution into the card and hiding only the duplicate global badge; post-fix evidence shows centered placement below the CTA.
- Follow-up P2: Admin panel was darker than requested. Fixed with a lighter `#114868` to `#236d89` ocean-blue gradient; text and cards remain legible.

**Primary Interactions and Runtime Checks**

- Admin and POS login routes reloaded successfully with hot-updated styles.
- Burhan logo and both Keifac attribution variants were visible.
- Browser console errors/warnings checked: none.

**Implementation Checklist**

- [x] Correct Burhan logo proportions and prominence.
- [x] Lighten Admin brand panel.
- [x] Polish Admin Keifac attribution.
- [x] Polish POS login and global Keifac attribution.
- [x] Verify desktop overflow and browser console.

**Follow-up Polish**

- No remaining P3 item is required for this requested change.

final result: passed
