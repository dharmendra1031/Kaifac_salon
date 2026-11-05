export function groupDayClosingDetails<
  I extends { invoiceNumber: string },
  P extends { invoiceNumber: string; amount: number },
>(items: readonly I[], payments: readonly P[]) {
  const invoices = new Map<
    string,
    { invoiceNumber: string; items: I[]; payments: P[]; totalReceived: number }
  >();
  const forInvoice = (invoiceNumber: string) => {
    let group = invoices.get(invoiceNumber);
    if (!group) {
      group = { invoiceNumber, items: [], payments: [], totalReceived: 0 };
      invoices.set(invoiceNumber, group);
    }
    return group;
  };

  for (const item of items) forInvoice(item.invoiceNumber).items.push(item);
  for (const payment of payments) {
    const group = forInvoice(payment.invoiceNumber);
    group.payments.push(payment);
    group.totalReceived += payment.amount;
  }
  return [...invoices.values()];
}
