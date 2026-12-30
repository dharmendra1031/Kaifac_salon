import { formatDate } from '../../../../shared/dateFormat';
import type { PosLocale } from '../../core/locale';
import { posTranslations, type PosTranslationKey } from '../../core/i18n';
import type { PosInvoice, PosWorkspace } from '../../core/types';

const statusTranslationKeys: Record<string, PosTranslationKey> = {
  POSTED: 'statusPosted',
  VOIDED: 'statusVoided',
  PAID: 'statusPaid',
  PARTIALLY_REFUNDED: 'statusPartiallyRefunded',
  REFUNDED: 'statusRefunded',
  UNPAID: 'statusUnpaid',
};

const paymentMethodTranslationKeys: Record<string, PosTranslationKey> = {
  CASH: 'paymentMethodCash',
  CARD: 'paymentMethodCard',
  KNET: 'paymentMethodKnet',
  WAMD: 'paymentMethodWamd',
  VISA: 'paymentMethodVisa',
  MASTERCARD: 'paymentMethodMastercard',
  APPLE_PAY: 'paymentMethodApplePay',
  UPI: 'paymentMethodUpi',
  WALLET: 'paymentMethodWallet',
  NET_BANKING: 'paymentMethodNetBanking',
};

export function PrintableReceipt({
  cashierName,
  invoice,
  locale,
  workspace,
}: {
  cashierName: string;
  invoice: PosInvoice;
  locale: PosLocale;
  workspace: PosWorkspace;
}) {
  const copy = posTranslations[locale];
  const currency = invoice.totals.currencyCode;
  const digits = invoice.totals.currencyDecimalDigits;
  const branch = workspace.branch;
  const salonName =
    invoice.invoice.salonName ||
    branch.salonName ||
    document.documentElement.dataset.salonName ||
    'Salon';
  const branchName = invoice.invoice.branchName || branch.name;
  const branchCode = invoice.invoice.branchCode || branch.code;
  const branchPhone = invoice.invoice.branchPhone || branch.phone;
  const branchEmail = invoice.invoice.branchEmail || branch.email;
  const address = [
    invoice.invoice.branchAddressLine1 || branch.addressLine1,
    invoice.invoice.branchAddressLine2 || branch.addressLine2,
    invoice.invoice.branchLocality || branch.locality,
    invoice.invoice.branchAdministrativeArea || branch.administrativeArea,
    invoice.invoice.branchPostalCode || branch.postalCode,
  ]
    .filter((value): value is string => Boolean(value?.trim()))
    .join(', ');
  const change = invoice.payments.reduce(
    (total, payment) => total + (payment.cashChangeReturnedAmount ?? 0),
    0,
  );
  const numberLocale = locale === 'ar' ? 'ar-KW' : locale === 'hi' ? 'hi-IN' : 'en-KW';
  const money = (value: number) =>
    new Intl.NumberFormat(numberLocale, {
      style: 'currency',
      currency,
      minimumFractionDigits: digits,
      maximumFractionDigits: digits,
    }).format(value);
  const status = (value: string) => {
    const key = statusTranslationKeys[value.trim().toUpperCase()];
    return key ? copy[key] : value.replaceAll('_', ' ');
  };
  const paymentName = (code: string, fallback: string) => {
    const key = paymentMethodTranslationKeys[code.trim().toUpperCase()];
    return key ? copy[key] : fallback;
  };
  const itemName = (nameEnglish: string, nameArabic: string) => {
    // Catalog snapshot abhi English/Arabic fields deta hai; Arabic missing ho to blank ke bajay English fallback safe hai.
    if (locale === 'ar' && nameArabic.trim()) return nameArabic;
    return nameEnglish;
  };
  const originalCashierName = invoice.invoice.cashierName?.trim();
  // Historical reprint me current logged-in operator ke bajay original invoice creator prefer hota hai.
  const receiptCashierName = originalCashierName || cashierName;

  return (
    <article className="printable-receipt" dir={locale === 'ar' ? 'rtl' : 'ltr'}>
      <header className="printable-receipt__business">
        <strong>{salonName}</strong>
        <span>
          {branchName} · {branchCode}
        </span>
        {address && <small>{address}</small>}
        {(branchPhone || branchEmail) && (
          <small>{[branchPhone, branchEmail].filter(Boolean).join(' · ')}</small>
        )}
      </header>

      <section className="printable-receipt__document">
        <div>
          <small>{copy.receipt}</small>
          <strong>{invoice.invoice.invoiceNumber}</strong>
        </div>
        <div>
          <small>{copy.businessDate}</small>
          <strong>{formatDate(invoice.invoice.localBusinessDate)}</strong>
        </div>
        <div>
          <small>{copy.customer}</small>
          <strong>{invoice.invoice.customerDisplayName}</strong>
        </div>
        <div>
          <small>{copy.cashier}</small>
          <strong>{receiptCashierName}</strong>
        </div>
      </section>

      <section className="printable-receipt__section">
        <h3>{copy.items}</h3>
        {invoice.lines.map((line) => (
          <div className="printable-receipt__line" key={line.id ?? `${line.type}-${line.itemId}`}>
            <span>
              <strong>{itemName(line.nameEnglish, line.nameArabic)}</strong>
              <small>
                {line.quantity} × {money(line.unitPrice)}
              </small>
            </span>
            <strong>{money(line.totalAmount)}</strong>
          </div>
        ))}
      </section>

      <dl className="printable-receipt__totals">
        <div>
          <dt>{copy.subtotal}</dt>
          <dd>{money(invoice.totals.grossAmount)}</dd>
        </div>
        {invoice.totals.discountAmount > 0 && (
          <div>
            <dt>{copy.discount}</dt>
            <dd>−{money(invoice.totals.discountAmount)}</dd>
          </div>
        )}
        <div>
          <dt>{copy.tax}</dt>
          <dd>{money(invoice.totals.taxAmount)}</dd>
        </div>
        {invoice.totals.roundingAmount !== 0 && (
          <div>
            <dt>{copy.rounding}</dt>
            <dd>{money(invoice.totals.roundingAmount)}</dd>
          </div>
        )}
        <div className="printable-receipt__grand-total">
          <dt>{copy.total}</dt>
          <dd>{money(invoice.totals.grandTotalAmount)}</dd>
        </div>
        {invoice.invoice.refundedAmount > 0 && (
          <div>
            <dt>{copy.refunded}</dt>
            <dd>{money(invoice.invoice.refundedAmount)}</dd>
          </div>
        )}
      </dl>

      <section className="printable-receipt__section">
        <h3>{copy.payments}</h3>
        {invoice.payments.map((payment) => (
          <div className="printable-receipt__line" key={payment.id}>
            <span>
              <strong>{paymentName(payment.methodCode, payment.methodName)}</strong>
              <small>{payment.paymentNumber}</small>
            </span>
            <strong>{money(payment.amount)}</strong>
          </div>
        ))}
        {change > 0 && (
          <div className="printable-receipt__line">
            <strong>{copy.changeReturned}</strong>
            <strong>{money(change)}</strong>
          </div>
        )}
      </section>

      <footer>
        <span>
          {status(invoice.invoice.status)} · {status(invoice.invoice.settlementStatus)}
        </span>
        <strong>{copy.thankYou}</strong>
      </footer>
    </article>
  );
}
