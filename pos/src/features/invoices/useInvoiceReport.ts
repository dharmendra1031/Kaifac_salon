import { useRef, useState } from 'react';
import { apiRequest } from '../../shared/api/apiClient';

interface InvoiceReportResponse {
  contentType: string;
  base64: string;
}

export function openInvoicePreview(): Window | null {
  const preview = window.open('about:blank', '_blank');
  if (preview) {
    preview.opener = null;
    preview.document.title = 'Preparing invoice';
    preview.document.body.textContent = 'Preparing invoice PDF...';
  }
  return preview;
}

export async function loadInvoiceReport(preview: Window, invoiceId: number, accessToken: string) {
  let objectUrl: string | null = null;
  try {
    const result = await apiRequest<InvoiceReportResponse>(
      `/api/pos/invoices/${invoiceId}/report`,
      { method: 'GET' },
      accessToken,
    );
    if (preview.closed) return;
    if (result.contentType !== 'application/pdf' || !result.base64) {
      throw new Error('The server did not return a valid invoice PDF.');
    }
    const binary = window.atob(result.base64);
    const bytes = Uint8Array.from(binary, (character) => character.charCodeAt(0));
    objectUrl = URL.createObjectURL(new Blob([bytes], { type: 'application/pdf' }));
    preview.location.replace(objectUrl);
    const previewUrl = objectUrl;
    const cleanupTimer = window.setInterval(() => {
      if (preview.closed) {
        URL.revokeObjectURL(previewUrl);
        window.clearInterval(cleanupTimer);
      }
    }, 1000);
  } catch (caught) {
    if (objectUrl) URL.revokeObjectURL(objectUrl);
    if (!preview.closed) preview.close();
    throw caught;
  }
}

export function useInvoiceReport(accessToken: string) {
  const busyRef = useRef(false);
  const [isOpeningReport, setIsOpeningReport] = useState(false);
  const [reportError, setReportError] = useState<string | null>(null);

  async function openInvoiceReport(invoiceId: number): Promise<void> {
    if (busyRef.current) return;

    setReportError(null);

    if (!Number.isSafeInteger(invoiceId) || invoiceId <= 0) {
      setReportError('A valid invoice is required.');
      return;
    }

    // Open synchronously from the click to avoid popup blocking after await.
    const preview = openInvoicePreview();

    if (!preview) {
      setReportError(
        'Allow pop-ups for this POS site, then click Print again.',
      );
      return;
    }

    busyRef.current = true;
    setIsOpeningReport(true);

    try {
      await loadInvoiceReport(preview, invoiceId, accessToken);
    } catch (caught: unknown) {
      setReportError(
        caught instanceof Error
          ? caught.message
          : 'The invoice report could not be generated. Please retry.',
      );
    } finally {
      busyRef.current = false;
      setIsOpeningReport(false);
    }
  }

  return {
    isOpeningReport,
    reportError,
    openInvoiceReport,
  };
}
