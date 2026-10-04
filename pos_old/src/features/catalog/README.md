# Catalog

Owns catalog loading, filtering, search and item cards.

Migration source: `checkout/CheckoutWorkspace.tsx`.

Target files:

- `CatalogPanel.tsx` — rendering only.
- `useCatalog.ts` — catalog fetch/search/filter state.

Do not put cart, payment or customer state in this folder.
