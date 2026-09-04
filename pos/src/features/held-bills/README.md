# Held bills

Owns the durable POS hold, restore, re-hold and discard workflows.

Held bills are stored by the backend in `pos_held_bills`; browser storage is not the source of truth. A restored bill remains active until it is either discarded or consumed by a successful POS invoice in the same server transaction.

Files:

- `heldBillsApi.ts` owns `/api/pos/held-bills` HTTP calls.
- `useHeldBills.ts` owns panel state and checkout restore/re-hold coordination.
- `HeldBillsPanel.tsx` owns the held-bill UI.

Final pricing, stock, tax, permissions and payments are never trusted from the held snapshot; checkout completion validates them again on the server.
