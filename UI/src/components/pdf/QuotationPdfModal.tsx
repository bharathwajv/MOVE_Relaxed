import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  CheckCircle2,
  ChevronDown,
  Download,
  ExternalLink,
  FileText,
  Loader2,
  Printer,
  RefreshCw,
  Share2,
  X,
} from 'lucide-react';

import { QuotationPdfDocument } from '@/components/pdf/QuotationPdfDocument';
import { Badge, Button } from '@/components/ui';
import {
  downloadPdfBytes,
  formatFileSize,
  loadPdfFonts,
  PDF_THEME_OPTIONS,
  printPdfUrl,
  renderPdfElement,
  sanitizeFilename,
} from '@/lib/pdf-engine';
import { useStore } from '@/store';
import type { PdfSettings, PdfTemplateStyle, PdfThemeId, Quotation } from '@/types';

interface QuotationPdfModalProps {
  quotation: Quotation | null;
  onClose: () => void;
  onShare?: (quotation: Quotation) => void;
  onConfirm?: (quotation: Quotation) => void;
}

export function useQuotationPdfDownloader() {
  const { state } = useStore();
  const [downloadingId, setDownloadingId] = useState<string | null>(null);

  const download = useCallback(
    async (quotation: Quotation, overrideSettings?: PdfSettings) => {
      setDownloadingId(quotation.id);
      try {
        const fonts = await loadPdfFonts();
        const client = state.clients.find((c) => c.id === quotation.clientId);
        const supervisor = state.employees.find((e) => e.id === quotation.supervisorId);
        const { bytes } = await renderPdfElement(
          <QuotationPdfDocument
            quotation={quotation}
            company={state.company}
            bank={state.bank}
            client={client}
            supervisor={supervisor}
            vehicles={state.vehicles}
            settings={overrideSettings ?? state.pdfSettings}
            fonts={fonts}
          />
        );
        const name = sanitizeFilename(`Quotation-${quotation.number || quotation.id}`);
        downloadPdfBytes(bytes, `${name}.pdf`);
      } finally {
        setDownloadingId((cur) => (cur === quotation.id ? null : cur));
      }
    },
    [state]
  );

  return { download, downloadingId };
}

export function QuotationPdfModal({
  quotation,
  onClose,
  onShare,
  onConfirm,
}: QuotationPdfModalProps) {
  const { state } = useStore();
  const [localSettings, setLocalSettings] = useState<PdfSettings>(state.pdfSettings);
  const [pdfUrl, setPdfUrl] = useState<string | null>(null);
  const [pdfBytes, setPdfBytes] = useState<Uint8Array | null>(null);
  const [durationMs, setDurationMs] = useState<number | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [renderTick, setRenderTick] = useState(0);
  const prevUrlRef = useRef<string | null>(null);

  // Sync preview settings whenever a quotation is opened or Admin defaults change.
  useEffect(() => {
    if (quotation) {
      setLocalSettings(state.pdfSettings);
    }
  }, [quotation, state.pdfSettings]);

  const client = useMemo(
    () => (quotation ? state.clients.find((c) => c.id === quotation.clientId) : undefined),
    [quotation, state.clients]
  );

  const supervisor = useMemo(
    () => (quotation ? state.employees.find((e) => e.id === quotation.supervisorId) : undefined),
    [quotation, state.employees]
  );

  const clientName = client
    ? client.type === 'B2B'
      ? client.businessName || client.name
      : client.name
    : '';

  const filename = quotation
    ? `${sanitizeFilename(`Quotation-${quotation.number || quotation.id}`)}.pdf`
    : 'quotation.pdf';

  useEffect(() => {
    if (!quotation) {
      if (prevUrlRef.current) {
        URL.revokeObjectURL(prevUrlRef.current);
        prevUrlRef.current = null;
      }
      setPdfUrl(null);
      setPdfBytes(null);
      setDurationMs(null);
      setError(null);
      return;
    }

    let cancelled = false;
    setLoading(true);
    setError(null);

    (async () => {
      try {
        const fonts = await loadPdfFonts();
        const { bytes, durationMs: ms } = await renderPdfElement(
          <QuotationPdfDocument
            quotation={quotation}
            company={state.company}
            bank={state.bank}
            client={client}
            supervisor={supervisor}
            vehicles={state.vehicles}
            settings={localSettings}
            fonts={fonts}
          />
        );
        if (cancelled) return;
        const blob = new Blob([bytes], { type: 'application/pdf' });
        const nextUrl = URL.createObjectURL(blob);
        if (prevUrlRef.current) {
          URL.revokeObjectURL(prevUrlRef.current);
        }
        prevUrlRef.current = nextUrl;
        setPdfBytes(bytes);
        setPdfUrl(nextUrl);
        setDurationMs(ms);
      } catch (err) {
        if (cancelled) return;
        setError(err instanceof Error ? err.message : 'Unable to generate PDF preview.');
      } finally {
        if (!cancelled) setLoading(false);
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [quotation, client, supervisor, state.company, state.bank, state.vehicles, localSettings, renderTick]);

  // Revoke object URL on unmount.
  useEffect(() => {
    return () => {
      if (prevUrlRef.current) {
        URL.revokeObjectURL(prevUrlRef.current);
        prevUrlRef.current = null;
      }
    };
  }, []);

  // Close on Escape.
  useEffect(() => {
    if (!quotation) return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onClose();
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [quotation, onClose]);

  if (!quotation) return null;

  const setTemplate = (template: PdfTemplateStyle) =>
    setLocalSettings((prev) => ({
      ...prev,
      template,
      showCftTable: template === 'detailed',
    }));

  const setTheme = (theme: PdfThemeId) =>
    setLocalSettings((prev) => ({ ...prev, theme }));

  const toggleFlag = (key: 'showBreakup' | 'showCftTable' | 'showUpiQr' | 'showWatermark' | 'showBankDetails') =>
    setLocalSettings((prev) => ({ ...prev, [key]: !prev[key] }));

  const hasBreakup = quotation.pricingMode === 'breakup' && quotation.breakup.length > 0;
  const activeSwatch = PDF_THEME_OPTIONS.find((t) => t.id === localSettings.theme)?.swatch ?? '#0f766e';

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/55 p-3 sm:p-5 backdrop-blur-[2px]">
      <div className="flex h-[92vh] w-full max-w-6xl flex-col overflow-hidden rounded-2xl border border-border bg-card shadow-2xl">
        {/* Modal Header */}
        <div className="flex items-center justify-between gap-3 border-b border-border px-5 py-3.5">
          <div className="flex min-w-0 items-center gap-3">
            <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-accent text-primary">
              <FileText className="h-5 w-5" />
            </div>
            <div className="min-w-0">
              <div className="flex flex-wrap items-center gap-2">
                <h2 className="truncate text-base font-semibold text-foreground">
                  Quotation {quotation.number || 'Draft'}
                </h2>
                <Badge
                  color={
                    quotation.status === 'Confirmed'
                      ? 'green'
                      : quotation.status === 'Pending'
                        ? 'amber'
                        : 'red'
                  }
                >
                  {quotation.status}
                </Badge>
                {pdfBytes && !loading && (
                  <span className="hidden rounded-full bg-muted px-2 py-0.5 text-[11px] font-medium text-muted-foreground sm:inline-flex">
                    {formatFileSize(pdfBytes.byteLength)}
                    {durationMs !== null ? ` · ${durationMs} ms` : ''}
                  </span>
                )}
              </div>
              <p className="truncate text-xs text-muted-foreground">
                {[clientName, quotation.fromCity && quotation.toCity ? `${quotation.fromCity} → ${quotation.toCity}` : '']
                  .filter(Boolean)
                  .join(' · ') || 'PDF preview powered by pdfcn & Forme'}
              </p>
            </div>
          </div>

          <button
            type="button"
            onClick={onClose}
            className="rounded-lg p-1.5 text-muted-foreground/80 transition hover:bg-muted hover:text-muted-foreground"
            aria-label="Close PDF viewer"
          >
            <X className="h-5 w-5" />
          </button>
        </div>

        {/* Interactive Toolbar */}
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-border bg-muted px-5 py-2.5">
          <div className="flex flex-wrap items-center gap-2">
            {/* Template Switch */}
            <div className="inline-flex rounded-lg border border-input bg-card p-0.5">
              {([
                { id: 'letter', label: 'Letter' },
                { id: 'detailed', label: 'Detailed + CFT' },
              ] as const).map((opt) => (
                <button
                  key={opt.id}
                  type="button"
                  onClick={() => setTemplate(opt.id)}
                  className={`rounded-md px-2.5 py-1 text-xs font-medium transition ${
                    localSettings.template === opt.id
                      ? 'bg-primary text-white shadow-sm'
                      : 'text-muted-foreground hover:bg-muted'
                  }`}
                >
                  {opt.label}
                </button>
              ))}
            </div>

            {/* Theme Picker */}
            <div className="relative flex items-center">
              <span
                className="pointer-events-none absolute left-2.5 h-2.5 w-2.5 rounded-full border border-black/10"
                style={{ backgroundColor: activeSwatch }}
              />
              <select
                value={localSettings.theme}
                onChange={(e) => setTheme(e.target.value as PdfThemeId)}
                aria-label="PDF theme"
                className="h-8 appearance-none rounded-lg border border-input bg-card pl-7 pr-8 text-xs font-medium text-foreground/90 focus:border-primary focus:outline-none focus:ring-2 focus:ring-ring/20"
              >
                {PDF_THEME_OPTIONS.map((opt) => (
                  <option key={opt.id} value={opt.id}>
                    {opt.label}
                  </option>
                ))}
              </select>
              <ChevronDown className="pointer-events-none absolute right-2 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-muted-foreground" />
            </div>
          </div>

          {/* Section Toggles */}
          <div className="flex flex-wrap items-center gap-1.5">
            {hasBreakup && (
              <TogglePill
                active={localSettings.showBreakup}
                label="Breakup"
                onClick={() => toggleFlag('showBreakup')}
              />
            )}
            <TogglePill
              active={localSettings.showCftTable}
              label="CFT Page"
              onClick={() => toggleFlag('showCftTable')}
            />
            <TogglePill
              active={localSettings.showBankDetails}
              label="Bank"
              onClick={() => toggleFlag('showBankDetails')}
            />
            {localSettings.showBankDetails && state.bank.upi && (
              <TogglePill
                active={localSettings.showUpiQr}
                label="UPI QR"
                onClick={() => toggleFlag('showUpiQr')}
              />
            )}
            <TogglePill
              active={localSettings.showWatermark}
              label="Watermark"
              onClick={() => toggleFlag('showWatermark')}
            />
          </div>
        </div>

        {/* Live PDF Canvas */}
        <div className="relative flex-1 bg-muted/80">
          {error ? (
            <div className="flex h-full flex-col items-center justify-center p-8 text-center">
              <div className="max-w-md rounded-xl border border-rose-200 bg-card p-6 shadow-sm">
                <p className="text-sm font-semibold text-rose-700">Failed to render PDF</p>
                <p className="mt-1 text-xs text-muted-foreground">{error}</p>
                <Button
                  variant="secondary"
                  className="mt-4"
                  onClick={() => setRenderTick((t) => t + 1)}
                >
                  <RefreshCw className="h-4 w-4" /> Retry
                </Button>
              </div>
            </div>
          ) : pdfUrl ? (
            <iframe
              key={pdfUrl}
              src={`${pdfUrl}#toolbar=1&navpanes=0`}
              title={`Quotation ${quotation.number} PDF preview`}
              className="h-full w-full border-0"
            />
          ) : (
            <div className="flex h-full flex-col items-center justify-center gap-3 text-muted-foreground">
              <Loader2 className="h-7 w-7 animate-spin text-primary" />
              <p className="text-sm font-medium">Generating quotation PDF...</p>
            </div>
          )}

          {loading && pdfUrl && (
            <div className="pointer-events-none absolute right-4 top-4 inline-flex items-center gap-2 rounded-full border border-border bg-card/95 px-3 py-1.5 text-xs font-medium text-foreground/90 shadow-md">
              <Loader2 className="h-3.5 w-3.5 animate-spin text-primary" />
              Updating preview…
            </div>
          )}
        </div>

        {/* Action Footer */}
        <div className="flex flex-wrap items-center justify-between gap-2 border-t border-border bg-card px-5 py-3">
          <div>
            {quotation.status === 'Pending' && onConfirm && (
              <Button
                variant="secondary"
                onClick={() => onConfirm(quotation)}
              >
                <CheckCircle2 className="h-4 w-4 text-emerald-600" /> Confirm & create job
              </Button>
            )}
          </div>
          <div className="flex flex-wrap items-center gap-2">
            {onShare && (
              <Button variant="secondary" onClick={() => onShare(quotation)}>
                <Share2 className="h-4 w-4" /> Share
              </Button>
            )}
            <Button
              variant="secondary"
              disabled={!pdfUrl || loading}
              onClick={() => {
                if (pdfUrl) window.open(pdfUrl, '_blank', 'noopener,noreferrer');
              }}
            >
              <ExternalLink className="h-4 w-4" /> Open
            </Button>
            <Button
              variant="secondary"
              disabled={!pdfUrl || loading}
              onClick={() => {
                if (pdfUrl) printPdfUrl(pdfUrl);
              }}
            >
              <Printer className="h-4 w-4" /> Print
            </Button>
            <Button
              disabled={!pdfBytes || loading}
              onClick={() => {
                if (pdfBytes) downloadPdfBytes(pdfBytes, filename);
              }}
            >
              <Download className="h-4 w-4" /> Download PDF
            </Button>
          </div>
        </div>
      </div>
    </div>
  );
}

function TogglePill({
  active,
  label,
  onClick,
}: {
  active: boolean;
  label: string;
  onClick: () => void;
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      className={`rounded-full border px-2.5 py-1 text-xs font-medium transition ${
        active
          ? 'border-primary bg-accent text-primary'
          : 'border-input bg-card text-muted-foreground hover:border-slate-400 hover:text-foreground/90'
      }`}
    >
      {label}
    </button>
  );
}
