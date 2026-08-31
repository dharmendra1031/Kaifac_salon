import type { PosInvoice, PosWorkspace } from '../../core/types';

type ReceiptLocale = 'en' | 'ar';

const labels = {
  en: {
    receipt: 'Receipt', customer: 'Customer', cashier: 'Cashier', date: 'Business date',
    items: 'Items', payments: 'Payments', subtotal: 'Subtotal', discount: 'Discount',
    tax: 'Tax', rounding: 'Rounding', total: 'Total', change: 'Change returned',
    refunded: 'Refunded', thankYou: 'Thank you for visiting.',
  },
  ar: {
    receipt: 'الإيصال', customer: 'العميل', cashier: 'أمين الصندوق', date: 'تاريخ العمل',
    items: 'العناصر', payments: 'المدفوعات', subtotal: 'المجموع الفرعي', discount: 'الخصم',
    tax: 'الضريبة', rounding: 'التقريب', total: 'الإجمالي', change: 'الباقي المعاد',
    refunded: 'المبلغ المسترد', thankYou: 'شكراً لزيارتكم.',
  },
} as const;

const arabicStatuses: Record<string, string> = {
  // POS me POSTED ka matlab invoice successfully record/post ho chuka hai; "مرحلة" galat tha kyunki uska matlab stage hota hai.
  POSTED: 'مرحّلة',
  VOIDED: 'ملغاة',
  PAID: 'مدفوعة',
  PARTIALLY_REFUNDED: 'مستردة جزئياً',
  REFUNDED: 'مستردة',
  UNPAID: 'غير مدفوعة',
};

const arabicPaymentMethods: Record<string, string> = {
  CASH: 'نقداً',
  CARD: 'بطاقة',
  KNET: 'كي نت',
  WAMD: 'ومض',
  VISA: 'فيزا',
  MASTERCARD: 'ماستركارد',
  APPLE_PAY: 'أبل باي',
  UPI: 'UPI',
  WALLET: 'محفظة',
  NET_BANKING: 'الخدمات المصرفية عبر الإنترنت',
};

export function PrintableReceipt({
  cashierName,
  invoice,
  locale,
  workspace,
}: {
  cashierName: string;
  invoice: PosInvoice;
  locale: ReceiptLocale;
  workspace: PosWorkspace;
}) {
  const copy = labels[locale];
  const currency = invoice.totals.currencyCode;
  const digits = invoice.totals.currencyDecimalDigits;
  const branch = workspace.branch;
  const salonName = branch.salonName
    || document.documentElement.dataset.salonName
    || 'Salon';
  const address = [branch.addressLine1, branch.addressLine2, branch.locality, branch.administrativeArea, branch.postalCode]
    .filter((value): value is string => Boolean(value?.trim()))
    .join(', ');
  const change = invoice.payments.reduce((total, payment) => total + (payment.cashChangeReturnedAmount ?? 0), 0);
  const money = (value: number) => new Intl.NumberFormat(locale === 'ar' ? 'ar' : 'en', {
    style: 'currency', currency, minimumFractionDigits: digits, maximumFractionDigits: digits,
  }).format(value);
  const status = (value: string) => locale === 'ar'
    ? arabicStatuses[value.trim().toUpperCase()] ?? value
    : value.replaceAll('_', ' ');
  const paymentName = (code: string, fallback: string) => locale === 'ar'
    ? arabicPaymentMethods[code.trim().toUpperCase()] ?? fallback
    : fallback;
  const itemName = (nameEnglish: string, nameArabic: string) => {
    // Arabic master text missing ho to receipt me blank item na aaye; English snapshot safe fallback hai.
    if (locale === 'ar' && nameArabic.trim()) return nameArabic;
    return nameEnglish;
  };

  return (
    <article className="printable-receipt" dir={locale === 'ar' ? 'rtl' : 'ltr'}>
      <header className="printable-receipt__business">
        <strong>{salonName}</strong>
        <span>{branch.name} · {branch.code}</span>
        {address && <small>{address}</small>}
        {(branch.phone || branch.email) && <small>{[branch.phone, branch.email].filter(Boolean).join(' · ')}</small>}
      </header>

      <section className="printable-receipt__document">
        <div><small>{copy.receipt}</small><strong>{invoice.invoice.invoiceNumber}</strong></div>
        <div><small>{copy.date}</small><strong>{invoice.invoice.localBusinessDate}</strong></div>
        <div><small>{copy.customer}</small><strong>{invoice.invoice.customerDisplayName}</strong></div>
        <div><small>{copy.cashier}</small><strong>{cashierName}</strong></div>
      </section>

      <section className="printable-receipt__section">
        <h3>{copy.items}</h3>
        {invoice.lines.map((line) => (
          <div className="printable-receipt__line" key={line.id ?? `${line.type}-${line.itemId}`}>
            <span><strong>{itemName(line.nameEnglish, line.nameArabic)}</strong><small>{line.quantity} × {money(line.unitPrice)}</small></span>
            <strong>{money(line.totalAmount)}</strong>
          </div>
        ))}
      </section>

      <dl className="printable-receipt__totals">
        <div><dt>{copy.subtotal}</dt><dd>{money(invoice.totals.grossAmount)}</dd></div>
        {invoice.totals.discountAmount > 0 && <div><dt>{copy.discount}</dt><dd>−{money(invoice.totals.discountAmount)}</dd></div>}
        <div><dt>{copy.tax}</dt><dd>{money(invoice.totals.taxAmount)}</dd></div>
        {invoice.totals.roundingAmount !== 0 && <div><dt>{copy.rounding}</dt><dd>{money(invoice.totals.roundingAmount)}</dd></div>}
        <div className="printable-receipt__grand-total"><dt>{copy.total}</dt><dd>{money(invoice.totals.grandTotalAmount)}</dd></div>
        {invoice.invoice.refundedAmount > 0 && <div><dt>{copy.refunded}</dt><dd>{money(invoice.invoice.refundedAmount)}</dd></div>}
      </dl>

      <section className="printable-receipt__section">
        <h3>{copy.payments}</h3>
        {invoice.payments.map((payment) => (
          <div className="printable-receipt__line" key={payment.id}>
            <span><strong>{paymentName(payment.methodCode, payment.methodName)}</strong><small>{payment.paymentNumber}</small></span>
            <strong>{money(payment.amount)}</strong>
          </div>
        ))}
        {change > 0 && <div className="printable-receipt__line"><strong>{copy.change}</strong><strong>{money(change)}</strong></div>}
      </section>

      <footer>
        <span>{status(invoice.invoice.status)} · {status(invoice.invoice.settlementStatus)}</span>
        <strong>{copy.thankYou}</strong>
      </footer>
    </article>
  );
}
