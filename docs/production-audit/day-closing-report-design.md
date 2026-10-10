# Day Closing Report implementation contract

Reference: `Salon_Day_Closing_Report_Format.docx` supplied on 2026-10-10, plus the employee/service columns shown in the accompanying screenshot. The document supplies headings and sample values. Runtime values must come from persisted salon transactions.

## Placement and scope

- Admin Reports owns the complete report and its print view. POS continues to open and close cash registers.
- Filter by one local business date and one authorized branch. Offer both branch-wide and individual cashier/register-session views. Do not combine currencies or branches.
- A session view uses its cashier and open/close interval. An open session has no final cash count or difference. A branch view aggregates every session for the branch/date and marks cash reconciliation incomplete if any included session is still open.
- Keep the `reports.view` permission, REPORTS module gate and branch authorization on the data endpoint. Export/print requires the corresponding export permission.

## Layout from the reference

Header: date, branch, cashier (or All cashiers), opening cash. Section order and headings:

1. **Sales Summary:** Service Sales, Product Sales, Gross Sales, Discount, Net Sales, Refund / Return, Net Collection.
2. **Payment Mode Summary:** Cash, KNET, Credit Card, Other, Total Collection.
3. **Cash Reconciliation:** Opening Cash, Cash Sales, Cash Refund, Other Cash Received, Expected Cash, Actual Cash Counted, Difference.
4. **Employee-wise Service Summary:** Employee, Service Name, No. of Services, Qty, Gross Amount, Discount, Net Amount; include subtotals/total. Attribute a line once using its primary assigned employee and label missing assignments clearly.
5. **Service Category Summary:** Category, Qty, Amount, Total.
6. **Invoice Summary:** Total, Paid, Credit / Due, Cancelled, Refund Invoices.

Final Closing repeats gross sales, discount, refund, net sales, collection by payment mode and total collection. End with Prepared By, Checked By and Manager / Cashier Signature blank lines.

## Accounting and edge rules

- Group posted invoice lines by their stored line type. Use stored invoice/line monetary values and refunds rather than current catalog prices. Voided invoices must not inflate posted sales.
- Payment mode totals use successful payment amounts less successful refunds by payment method. A returned invoice can be from an earlier business date; show the resulting sales/collection timing difference instead of inventing a balancing entry.
- Cash reconciliation uses the register's persisted received, change, refund, expected, declared and variance values. Do not display an unclosed register as a completed close.
- Current POS posting records invoices as PAID. Credit / Due is therefore zero until a supported credit sale workflow exists; never fabricate it from sample data.
- Other Cash Received currently has no dedicated POS transaction source. Display zero with a clear unavailable indicator until such a source exists.
- Preserve three decimal places for KWD and use the selected branch currency precision for other branches.

## Acceptance

- Real SQL tests: one service and one product sale, discount, split payment, refund, void, two cashiers/sessions, branch separation, open session, and empty day. Check section totals and branch-versus-session sums.
- Admin browser test: both scope choices, loading/empty/error states, responsive table, exact section/column order, and print layout.
- Run `scripts/verify-development.ps1`; report its existing code-structure failures separately until resolved.
