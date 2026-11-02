import { useEffect, useRef, useState } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosSession } from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';
import { openDayClosingPdf } from './dayClosingPrint';
import './day-closing-report.css';

interface SessionOption {
  id: number;
  cashier: string;
  openedAtUtc: string;
}

interface DayClosingSummary {
  branchName: string;
  sessions: SessionOption[];
}

export function DayClosingReport({
  branchId,
  businessDate,
  session,
}: {
  branchId: number;
  businessDate: string;
  session: PosSession;
}) {
  const { locale } = usePosLocale();
  const [date, setDate] = useState(businessDate);
  const [registerSessionId, setRegisterSessionId] = useState('');
  const [format, setFormat] = useState<'a4' | '80mm'>('80mm');
  const [summary, setSummary] = useState<DayClosingSummary | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);
  const [printing, setPrinting] = useState(false);
  const printingRef = useRef(false);
  const canPrint = session.user.permissions.some((permission) =>
    ['reports.export', 'pos.day_closing_report'].includes(permission),
  );

  useEffect(() => {
    setDate(businessDate);
    setRegisterSessionId('');
    setSummary(null);
  }, [branchId, businessDate, session.accessToken]);

  useEffect(() => {
    const controller = new AbortController();
    const query = new URLSearchParams({ date, branchId: String(branchId) });
    setLoading(true);
    setError(null);
    setSummary(null);
    void apiRequest<DayClosingSummary>(
      `/api/reports/day-closing?${query}`,
      { signal: controller.signal },
      session.accessToken,
    )
      .then((result) => {
        if (!controller.signal.aborted) setSummary(result);
      })
      .catch((caught: unknown) => {
        if (!controller.signal.aborted)
          setError(caught instanceof Error ? caught.message : 'Unable to load Day Closing Report.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [branchId, date, session.accessToken]);

  async function print() {
    if (!summary || !canPrint || printingRef.current) return;
    const preview = window.open('about:blank', '_blank');
    if (!preview) {
      setError('Allow pop-ups for this POS site, then click Print again.');
      return;
    }
    preview.opener = null;
    preview.document.title = 'Preparing Day Closing Report';
    preview.document.body.textContent = 'Preparing PDF...';
    printingRef.current = true;
    setPrinting(true);
    setError(null);
    try {
      await openDayClosingPdf(
        preview,
        {
          date,
          branchId,
          registerSessionId,
          format,
          language: locale === 'ar' ? 'ar' : 'en',
        },
        session.accessToken,
      );
    } catch (caught: unknown) {
      if (!preview.closed) preview.close();
      setError(caught instanceof Error ? caught.message : 'Unable to prepare Day Closing Report.');
    } finally {
      printingRef.current = false;
      setPrinting(false);
    }
  }

  return (
    <section className="pos-day-closing" aria-label="Day Closing Report">
      <h3>Day Closing Report</h3>
      <p>
        {summary?.branchName ?? 'Current branch'} · {date}
      </p>
      <div className="pos-day-closing__controls">
        <label>
          Business date
          <input
            type="date"
            value={date}
            max={businessDate}
            onChange={(event) => {
              setRegisterSessionId('');
              setDate(event.target.value);
            }}
          />
        </label>
        <label>
          Register session
          <select
            value={registerSessionId}
            disabled={loading || !summary}
            onChange={(event) => setRegisterSessionId(event.target.value)}
          >
            <option value="">Whole branch / day</option>
            {summary?.sessions.map((item) => (
              <option key={item.id} value={item.id}>
                {item.cashier} ·{' '}
                {new Date(item.openedAtUtc).toLocaleTimeString(
                  locale === 'ar' ? 'ar-KW' : 'en-KW',
                  { hour: '2-digit', minute: '2-digit' },
                )}{' '}
                · #{item.id}
              </option>
            ))}
          </select>
        </label>
        <label>
          Print format
          <select
            value={format}
            onChange={(event) => setFormat(event.target.value as 'a4' | '80mm')}
          >
            <option value="a4">A4</option>
            <option value="80mm">80mm thermal</option>
          </select>
        </label>
      </div>
      {loading && <p role="status">Loading report...</p>}
      {error && <p role="alert">{error}</p>}
      {!canPrint && <p role="status">Ask your administrator for Day Closing print access.</p>}
      <button
        type="button"
        disabled={!summary || loading || printing || !canPrint || !date}
        onClick={() => void print()}
      >
        {printing ? 'Preparing PDF...' : 'Print Day Closing Report'}
      </button>
    </section>
  );
}
