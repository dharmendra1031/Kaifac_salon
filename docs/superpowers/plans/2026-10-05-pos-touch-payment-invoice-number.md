# POS Touch Payment and Invoice Number Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task by task. Steps use checkbox syntax for tracking.

**Goal:** Make payment entry usable on a touchscreen and show the exact invoice number before final confirmation.

**Architecture:** Reserve a branch/POS scoped invoice number against the sale idempotency key in the existing idempotency table, inside a serializable transaction. The final sale uses that reservation. The POS keeps the key for one draft and shows the reserved number; the payment dialog has one selected method and a numeric keypad for amount entry.

**Tech Stack:** ASP.NET Core 8, EF Core SQL Server, React 19, TypeScript, existing POS CSS.

**Spec:** User requests on 2026-10-05 in this conversation; exact early reservation with accepted numbering gaps, touchscreen keypad, selected text, and no duplicate payment method grid.

## Global Constraints

- Work on existing `development` branch; preserve POS sale retry and branch isolation.
- Keep trusted totals and invoice number allocation on backend.
- Use existing CSS files; avoid a new CSS layer.
- Do not touch Flutter or production data.

## Review Focus

- Two terminals reserve concurrently in one branch/POS: numbers must differ.
- A retry with the same key returns the same number, including after posting.
- A different branch or user cannot adopt another draft's reservation.
- A canceled draft may leave a numbering gap, but cannot reuse its number.
- Keypad must honor currency precision and not submit a sale on a digit tap.

---

### Task 1: Exact invoice reservation

**Files:** POS contracts/service/endpoint, existing idempotency record, backend integration verification.

- [ ] Add failing checks for same-key reuse, concurrent distinct keys, wrong branch, and posting with the reserved number.
- [x] Reuse the existing idempotency record keyed by salon and sale key; no migration.
- [ ] Allocate and save the sequence and reservation atomically with serializable isolation.
- [ ] Make sale posting reuse a reservation only for its originating branch and user.
- [ ] Verify backend build and isolated database behavior.

### Task 2: Touch payment entry

**Files:** POS payment dialog/list/hook, focused keypad utility/component, existing overlay CSS.

- [ ] Add failing keypad checks for decimal precision, clear, backspace, and selected-value replacement.
- [ ] Replace duplicate method buttons with selected method display and a small correction control.
- [ ] Provide a large numeric keypad for cash tender and split amounts; select field text on focus.
- [ ] Keep reference entry and final review for noncash payments.
- [ ] Verify keyboard and touch flows at desktop and tablet/mobile widths.

### Task 3: Invoice number in checkout

**Files:** POS checkout API/hook/header/cart, language copy.

- [ ] Reserve after the first valid quote, persist its key for the draft, and show the returned number.
- [ ] Reuse the same key on retries and final post; clear it only for a new draft or branch.
- [ ] Show a clear loading/error state if reservation fails, and prevent posting an unreserved draft from this client.
- [ ] Verify the displayed number equals the posted invoice number.

### Task 4: Final gate

- [ ] Run relevant POS checks, backend build, `scripts/verify-development.ps1`, and browser payment flow without submitting real data.
- [ ] Report any pre-existing gate failures separately.
