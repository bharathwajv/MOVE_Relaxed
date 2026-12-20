import { useEffect, useMemo, useState } from 'react';
import type { Client, Quotation, QuotationLine } from '../types';
import { useStore } from '../store';
import { amountInWords, formatINR, suggestVehicle, today, totalCft, uid, utilizationPct, quotationTotals, formatDate } from '../lib';
import { Badge, Button, EmptyState, Field, Modal, Pagination, Select, TextArea, TextInput, Toggle } from './ui';
import { ClientSearchSelect } from './ClientSearchSelect';
import { coverTypes, movementTypes, paymentModes } from '../demo';
import { MessageCircle, Mail, Plus, Download, Eye, Loader2, Search, Trash2 } from 'lucide-react';
import { QuotationPdfModal, useQuotationPdfDownloader } from './pdf/QuotationPdfModal';

export default function Quotations({
  initialClientId,
  onConsumeInitialClient,
}: {
  initialClientId?: string | null;
  onConsumeInitialClient?: () => void;
}) {
  const { state, upsertQuotation, confirmQuotation, logCommunication } = useStore();
  const { download: downloadPdf, downloadingId } = useQuotationPdfDownloader();
  const [editing, setEditing] = useState<Quotation | null>(null);
  const [viewing, setViewing] = useState<Quotation | null>(null);
  const [statusFilter, setStatusFilter] = useState('All');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [shareQ, setShareQ] = useState<Quotation | null>(null);

  const clientById = (id: string): Client | undefined => state.clients.find((c) => c.id === id);

  const filtered = useMemo(() => {
    const q = search.trim().toLowerCase();
    return state.quotations.filter((qt) => {
      if (statusFilter !== 'All' && qt.status !== statusFilter) return false;
      if (!q) return true;
      const c = clientById(qt.clientId);
      const hay = `${qt.number} ${c?.name ?? ''} ${c?.businessName ?? ''}`.toLowerCase();
      return hay.includes(q);
    });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [state.quotations, state.clients, statusFilter, search]);

  useEffect(() => {
    setPage(1);
  }, [statusFilter, search]);

  const totalPages = Math.max(1, Math.ceil(filtered.length / pageSize));
  const safePage = Math.min(page, totalPages);
  const paginatedQuotations = useMemo(
    () => filtered.slice((safePage - 1) * pageSize, safePage * pageSize),
    [filtered, safePage, pageSize]
  );

  const newQuote = (clientId = '') => {
    const defaultTerms = state.termsSets.find((t) => t.isDefault) ?? state.termsSets[0];
    setEditing({
      id: '',
      number: '',
      clientId,
      date: today(),
      fromAddress: '',
      fromCity: '',
      toAddress: '',
      toCity: '',
      movementDate: '',
      movementStartTime: '09:00',
      movementEndTime: '13:00',
      movementType: 'Local',
      loadingFloor: 0,
      loadingLift: true,
      deliveryFloor: 0,
      deliveryLift: true,
      storageNeeded: false,
      paymentMode: 'Bank Transfer',
      vehicleName: '',
      coverType: coverTypes[0],
      supervisorId: '',
      lines: [],
      manualCft: 0,
      pricingMode: 'lump',
      lumpAmount: 0,
      breakup: [],
      perFloorRate: state.perFloorRate,
      discount: 0,
      gstPercent: state.gstPercent,
      advance: 0,
      status: 'Pending',
      terms: defaultTerms?.terms ?? '',
      createdAt: '',
    });
  };

  useEffect(() => {
    if (!initialClientId) return;
    newQuote(initialClientId);
    onConsumeInitialClient?.();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [initialClientId]);

  return (
    <div>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold text-foreground">Quotations</h1>
          <p className="text-sm text-muted-foreground">{state.quotations.length} total</p>
        </div>
        <Button onClick={() => newQuote()}>
          <Plus className="h-4 w-4" /> New quotation
        </Button>
      </div>

      <div className="mt-4 flex flex-wrap items-center gap-3">
        <Select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)} className="w-full sm:w-40">
          {['All', 'Pending', 'Confirmed', 'Cancelled', 'Lost'].map((s) => (
            <option key={s}>{s}</option>
          ))}
        </Select>
        <div className="relative w-full sm:w-64">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground/80" />
          <TextInput value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Search number or client" className="!pl-9 w-full" />
        </div>
      </div>

      <div className="mt-4 overflow-hidden rounded-xl border border-border bg-card">
        {filtered.length === 0 ? (
          <div className="p-6">
            <EmptyState title="No quotations" hint="Create your first quotation to get started." />
          </div>
        ) : (
          <>
          <div className="overflow-x-auto">
          <table className="w-full min-w-[740px] text-left text-sm">
            <thead className="bg-muted text-xs uppercase tracking-wide text-muted-foreground">
              <tr>
                <th className="px-5 py-3 font-medium">Number</th>
                <th className="px-5 py-3 font-medium">Client</th>
                <th className="px-5 py-3 font-medium">Route</th>
                <th className="px-5 py-3 font-medium">Date</th>
                <th className="px-5 py-3 font-medium">Gross total</th>
                <th className="px-5 py-3 font-medium">Status</th>
                <th className="px-5 py-3" />
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {paginatedQuotations.map((q) => {
                const totals = quotationTotals(q);
                return (
                  <tr key={q.id} className="hover:bg-muted transition-colors">
                    <td className="px-5 py-3 font-medium text-primary">{q.number || '—'}</td>
                    <td className="px-5 py-3 text-foreground/90">
                      {(() => {
                        const c = clientById(q.clientId);
                        return c ? (c.type === 'B2B' ? c.businessName : c.name) : '—';
                      })()}
                    </td>
                    <td className="px-5 py-3 text-muted-foreground">{q.fromCity} → {q.toCity}</td>
                    <td className="px-5 py-3 text-muted-foreground">{formatDate(q.movementDate)}</td>
                    <td className="px-5 py-3 font-medium text-foreground">{formatINR(totals.gross)}</td>
                    <td className="px-5 py-3">
                      <Select
                        aria-label={`Change status for ${q.number || 'quotation'}`}
                        value={q.status}
                        onChange={(e) => {
                          const nextStatus = e.target.value as Quotation['status'];
                          if (nextStatus === 'Confirmed') {
                            confirmQuotation(q.id);
                          } else {
                            upsertQuotation({ ...q, status: nextStatus });
                          }
                        }}
                        className={`w-32 h-8 text-xs font-medium ${
                          q.status === 'Confirmed'
                            ? 'border-emerald-300 bg-emerald-50 text-emerald-800 dark:border-emerald-800 dark:bg-emerald-950/40 dark:text-emerald-300'
                            : q.status === 'Pending'
                              ? 'border-amber-300 bg-amber-50 text-amber-800 dark:border-amber-800 dark:bg-amber-950/40 dark:text-amber-300'
                              : 'border-rose-300 bg-rose-50 text-rose-700 dark:border-rose-800 dark:bg-rose-950/40 dark:text-rose-300'
                        }`}
                      >
                        <option value="Pending">Pending</option>
                        <option value="Confirmed">Confirmed</option>
                        <option value="Cancelled">Cancelled</option>
                        <option value="Lost">Lost</option>
                      </Select>
                    </td>
                    <td className="px-5 py-3 text-right">
                      <div className="flex justify-end gap-1">
                        <Button variant="ghost" className="!px-2.5" onClick={() => setViewing(q)} title="View PDF">
                          <Eye className="h-4 w-4" /> PDF
                        </Button>
                        <Button
                          variant="ghost"
                          className="!px-2"
                          disabled={downloadingId === q.id}
                          onClick={() => downloadPdf(q)}
                          title="Download PDF"
                          aria-label={`Download PDF for ${q.number}`}
                        >
                          {downloadingId === q.id ? (
                            <Loader2 className="h-4 w-4 animate-spin" />
                          ) : (
                            <Download className="h-4 w-4" />
                          )}
                        </Button>
                        <Button variant="ghost" onClick={() => setEditing({ ...q, lines: [...q.lines], breakup: [...q.breakup] })}>
                          Edit
                        </Button>
                      </div>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
          </div>
          <Pagination
            page={safePage}
            pageSize={pageSize}
            total={filtered.length}
            onPageChange={setPage}
            onPageSizeChange={setPageSize}
          />
          </>
        )}
      </div>

      {editing && (
        <QuotationWizard
          key={editing.id || 'new'}
          quotation={editing}
          onChange={setEditing}
          onClose={() => setEditing(null)}
          onSave={(finalQ) => {
            upsertQuotation({ ...finalQ, id: finalQ.id || `quo-${Date.now()}` });
            setEditing(null);
          }}
        />
      )}

      <QuotationPdfModal
        quotation={viewing}
        onClose={() => setViewing(null)}
        onConfirm={(q) => {
          confirmQuotation(q.id);
          setViewing(null);
        }}
        onShare={(q) => {
          setShareQ(q);
          setViewing(null);
        }}
      />

      <ShareModal
        quotation={shareQ}
        onClose={() => setShareQ(null)}
        onShare={(channel) => {
          if (!shareQ) return;
          const c = clientById(shareQ.clientId);
          logCommunication({
            clientId: shareQ.clientId,
            channel,
            sender: channel === 'WhatsApp' ? state.company.phone : state.company.email,
            message: `Quotation ${shareQ.number} shared via ${channel}`,
            documentType: 'Quotation PDF',
          });
          if (channel === 'WhatsApp' && c) {
            const text = encodeURIComponent(
              `Hello ${c.type === 'B2B' ? c.businessName || c.contactPerson : c.name}, please find your quotation ${shareQ.number} from ${state.company.name}. Amount: ${formatINR(quotationTotals(shareQ).gross)}.`
            );
            window.open(`https://wa.me/${c.phone.replace(/[^0-9]/g, '')}?text=${text}`, '_blank');
          }
          setShareQ(null);
        }}
      />
    </div>
  );
}

function ShareModal({
  quotation,
  onClose,
  onShare,
}: {
  quotation: Quotation | null;
  onClose: () => void;
  onShare: (channel: 'WhatsApp' | 'Email') => void;
}) {
  return (
    <Modal open={!!quotation} title={`Share ${quotation?.number ?? ''}`} onClose={onClose}>
      <p className="text-sm text-muted-foreground">
        Choose how to send this quotation. Every share is recorded in the client's communication history.
      </p>
      <div className="mt-4 grid grid-cols-2 gap-3">
        <Button variant="secondary" onClick={() => onShare('WhatsApp')}>
          <MessageCircle className="h-4 w-4" /> WhatsApp
        </Button>
        <Button variant="secondary" onClick={() => onShare('Email')}>
          <Mail className="h-4 w-4" /> Email
        </Button>
      </div>
    </Modal>
  );
}

const wizardSteps = ['Client', 'Movement', 'Inventory & Vehicle', 'Pricing', 'Terms & Review'];

function QuotationWizard({
  quotation,
  onChange,
  onClose,
  onSave,
}: {
  quotation: Quotation;
  onChange: (q: Quotation) => void;
  onClose: () => void;
  onSave: (q: Quotation) => void;
}) {
  const { state, nextQuotationNumber } = useStore();
  const q = quotation;
  const set = (patch: Partial<Quotation>) => onChange({ ...q, ...patch });
  const linesCft = totalCft(q.lines);
  const cft = q.manualCft > 0 ? q.manualCft : linesCft;
  const suggested = suggestVehicle(cft, state.vehicles);
  const chosen = state.vehicles.find((v) => v.name === q.vehicleName);
  const totals = quotationTotals(q);
  const [step, setStep] = useState(0);
  const [error, setError] = useState('');

  const applySuggestion = (nextCft: number) =>
    set({ vehicleName: suggestVehicle(nextCft, state.vehicles)?.name ?? q.vehicleName });

  const setManualCft = (value: number) => {
    const patch: Partial<Quotation> = { manualCft: value };
    if (value > 0) patch.vehicleName = suggestVehicle(value, state.vehicles)?.name ?? q.vehicleName;
    set(patch);
  };

  const next = () => {
    if (step === 0 && !q.clientId) {
      setError('Select a client to continue.');
      return;
    }
    setError('');
    setStep((s) => Math.min(s + 1, wizardSteps.length - 1));
  };

  const save = () => {
    if (!q.clientId) {
      setError('Select a client before saving.');
      setStep(0);
      return;
    }
    setError('');
    onSave({ ...q, number: q.number || nextQuotationNumber() });
  };

  return (
    <Modal open title={q.id ? `Edit ${q.number}` : 'New quotation'} onClose={onClose} wide>
      <div className="flex flex-wrap gap-1.5">
        {wizardSteps.map((label, i) => (
          <button
            key={label}
            onClick={() => { setError(''); setStep(i); }}
            className={`flex items-center gap-1.5 rounded-full px-3 py-1.5 text-xs font-medium transition ${
              i === step
                ? 'bg-primary text-white'
                : i < step
                  ? 'bg-accent text-primary hover:bg-accent'
                  : 'bg-muted text-muted-foreground hover:bg-muted'
            }`}
          >
            <span className={`flex h-4 w-4 items-center justify-center rounded-full text-[10px] ${i <= step ? 'bg-card/25' : 'bg-slate-300 text-muted-foreground'}`}>
              {i < step ? '✓' : i + 1}
            </span>
            {label}
          </button>
        ))}
      </div>

      <div className="mt-6 min-h-72">
        {step === 0 && (
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label="Client" required className="sm:col-span-2">
              <ClientSearchSelect value={q.clientId} onChange={(clientId) => set({ clientId })} />
            </Field>
            <Field label="Quotation number">
              <TextInput value={q.number || nextQuotationNumber()} readOnly className="bg-muted text-muted-foreground" />
            </Field>
            <Field label="Quotation date">
              <TextInput type="date" value={q.date} onChange={(e) => set({ date: e.target.value })} />
            </Field>
            <p className="text-xs text-muted-foreground sm:col-span-2">
              Only the client is required. Everything else is optional and can be filled later.
            </p>
          </div>
        )}

        {step === 1 && (
          <div>
            <div className="grid gap-4 sm:grid-cols-3">
              <Field label="From address" className="sm:col-span-2">
                <TextInput value={q.fromAddress} onChange={(e) => set({ fromAddress: e.target.value })} />
              </Field>
              <Field label="From city">
                <TextInput value={q.fromCity} onChange={(e) => set({ fromCity: e.target.value })} />
              </Field>
              <Field label="To address" className="sm:col-span-2">
                <TextInput value={q.toAddress} onChange={(e) => set({ toAddress: e.target.value })} />
              </Field>
              <Field label="To city">
                <TextInput value={q.toCity} onChange={(e) => set({ toCity: e.target.value })} />
              </Field>
              <Field label="Date of movement">
                <TextInput type="date" value={q.movementDate} onChange={(e) => set({ movementDate: e.target.value })} />
              </Field>
              <Field label="Approx. start time">
                <TextInput
                  type="time"
                  value={q.movementStartTime ?? '09:00'}
                  onChange={(e) => set({ movementStartTime: e.target.value })}
                />
              </Field>
              <Field label="Approx. end time">
                <TextInput
                  type="time"
                  value={q.movementEndTime ?? '13:00'}
                  onChange={(e) => set({ movementEndTime: e.target.value })}
                />
              </Field>
              <Field label="Movement type">
                <Select value={q.movementType} onChange={(e) => set({ movementType: e.target.value })}>
                  {movementTypes.map((m) => <option key={m}>{m}</option>)}
                </Select>
              </Field>
              <Field label="Payment mode">
                <Select value={q.paymentMode} onChange={(e) => set({ paymentMode: e.target.value })}>
                  {paymentModes.map((m) => <option key={m}>{m}</option>)}
                </Select>
              </Field>
              <Field label="Supervisor">
                <Select value={q.supervisorId} onChange={(e) => set({ supervisorId: e.target.value })}>
                  <option value="">Assign supervisor…</option>
                  {state.employees.map((e) => (
                    <option key={e.id} value={e.id}>
                      {e.name} — {e.designation} ({e.phone})
                    </option>
                  ))}
                </Select>
              </Field>
            </div>
            <div className="mt-4 grid gap-4 sm:grid-cols-4">
              <Field label="Loading floor">
                <TextInput type="number" min={0} value={q.loadingFloor} onChange={(e) => set({ loadingFloor: +e.target.value })} />
              </Field>
              <div className="flex items-end pb-2">
                <Toggle checked={q.loadingLift} onChange={(v) => set({ loadingLift: v })} label="Lift available" />
              </div>
              <Field label="Delivery floor">
                <TextInput type="number" min={0} value={q.deliveryFloor} onChange={(e) => set({ deliveryFloor: +e.target.value })} />
              </Field>
              <div className="flex items-end pb-2">
                <Toggle checked={q.deliveryLift} onChange={(v) => set({ deliveryLift: v })} label="Lift available" />
              </div>
            </div>
            <div className="mt-3">
              <Toggle checked={q.storageNeeded} onChange={(v) => set({ storageNeeded: v })} label="Storage needed" />
            </div>
          </div>
        )}

        {step === 2 && (
          <div>
            <div className="rounded-xl border border-primary/30 bg-accent p-4">
              <Field label="Total CFT (enter manually)">
                <TextInput
                  type="number"
                  min={0}
                  value={q.manualCft || ''}
                  onChange={(e) => setManualCft(+e.target.value)}
                  placeholder="e.g. 420"
                  className="!max-w-40"
                />
              </Field>
              <p className="mt-2 text-xs text-accent-foreground">
                Enter the total volume yourself. The suggested vehicle below updates automatically and stays editable.
                The itemised list is optional — use it only if you want a per-item breakup.
              </p>
            </div>

            <div className="mt-4 grid gap-4 sm:grid-cols-3">
              <Field label="Suggested vehicle">
                <div className="rounded-lg border border-primary/30 bg-accent px-3 py-2 text-sm text-accent-foreground">
                  {suggested ? `${suggested.name} (${suggested.capacityCft} CFT)` : 'Add vehicle types in Admin'}
                </div>
              </Field>
              <Field label="Selected vehicle">
                <Select value={q.vehicleName} onChange={(e) => set({ vehicleName: e.target.value })}>
                  <option value="">Select…</option>
                  {state.vehicles.filter((v) => v.active).map((v) => (
                    <option key={v.id} value={v.name}>{v.name} — {v.capacityCft} CFT</option>
                  ))}
                </Select>
              </Field>
              <Field label="Cover type">
                <Select value={q.coverType} onChange={(e) => set({ coverType: e.target.value })}>
                  {coverTypes.map((c) => <option key={c}>{c}</option>)}
                </Select>
              </Field>
            </div>
            {chosen && cft > 0 && (
              <div className="mt-2">
                <div className="h-2 w-full overflow-hidden rounded-full bg-muted">
                  <div
                    className={`h-full rounded-full transition-all ${utilizationPct(cft, chosen.capacityCft) > 100 ? 'bg-rose-500' : 'bg-primary'}`}
                    style={{ width: `${Math.min(100, utilizationPct(cft, chosen.capacityCft))}%` }}
                  />
                </div>
                <p className="mt-1 text-xs text-muted-foreground">
                  Utilization: {utilizationPct(cft, chosen.capacityCft)}% ({cft.toFixed(1)} / {chosen.capacityCft} CFT)
                </p>
              </div>
            )}

            <details className="mt-5 rounded-lg border border-border p-4">
              <summary className="cursor-pointer text-sm font-medium text-foreground/90">
                Optional: itemised inventory ({linesCft.toFixed(1)} CFT from {q.lines.length} rows)
              </summary>
              <div className="mt-3 space-y-2">
                {q.lines.map((line) => (
                  <div key={line.id} className="grid grid-cols-12 items-center gap-2">
                    <div className="col-span-6">
                      <Select
                        value=""
                        onChange={(e) => {
                          const item = state.items.find((i) => i.id === e.target.value);
                          if (item) set({
                            lines: q.lines.map((l) => (l.id === line.id ? { ...l, name: item.name, cftEach: item.cft } : l)),
                          });
                        }}
                      >
                        <option value="">{line.name || 'Pick an item…'}</option>
                        {state.categories.map((cat) => (
                          <optgroup key={cat.id} label={cat.name}>
                            {state.items.filter((i) => i.categoryId === cat.id).map((i) => (
                              <option key={i.id} value={i.id}>{i.name} — {i.cft} CFT</option>
                            ))}
                          </optgroup>
                        ))}
                      </Select>
                    </div>
                    <div className="col-span-2">
                      <TextInput
                        type="number" min={1} value={line.qty}
                        onChange={(e) => set({ lines: q.lines.map((l) => (l.id === line.id ? { ...l, qty: +e.target.value } : l)) })}
                      />
                    </div>
                    <div className="col-span-2">
                      <TextInput
                        type="number" min={0} value={line.cftEach}
                        onChange={(e) => set({ lines: q.lines.map((l) => (l.id === line.id ? { ...l, cftEach: +e.target.value } : l)) })}
                      />
                    </div>
                    <div className="col-span-1 text-right text-sm font-medium text-foreground/90">
                      {(line.qty * line.cftEach).toFixed(1)}
                    </div>
                    <div className="col-span-1 text-right">
                      <button
                        onClick={() => set({ lines: q.lines.filter((l) => l.id !== line.id) })}
                        className="rounded p-1 text-muted-foreground/80 hover:bg-rose-50 hover:text-rose-600"
                      >
                        <Trash2 className="h-4 w-4" />
                      </button>
                    </div>
                  </div>
                ))}
                <Button
                  variant="secondary"
                  onClick={() => set({ lines: [...q.lines, { id: uid(), name: '', qty: 1, cftEach: 0 } as QuotationLine] })}
                >
                  <Plus className="h-4 w-4" /> Add item row
                </Button>
                <p className="text-xs text-muted-foreground">
                  Itemised total: {linesCft.toFixed(1)} CFT. This is only used when the manual total above is empty.
                </p>
              </div>
            </details>
          </div>
        )}

        {step === 3 && (() => {
          const selectedClient = state.clients.find((c) => c.id === q.clientId);
          const clientJobsCount = state.jobs.filter(
            (j) => j.clientId === q.clientId && j.status !== 'Cancelled'
          ).length;
          const completedJobsCount = state.jobs.filter(
            (j) => j.clientId === q.clientId && j.status === 'Completed'
          ).length;
          const clientQuotationCount = state.quotations.filter(
            (qt) => qt.clientId === q.clientId && qt.id !== q.id && qt.status !== 'Cancelled' && qt.status !== 'Lost'
          ).length;
          const discountBase = totals.subTotal + totals.floorCharge;
          return (
          <div>
            <div className="flex flex-wrap items-center justify-between gap-2">
              <h3 className="text-sm font-semibold text-foreground">Pricing</h3>
              <div className="flex rounded-lg border border-input bg-card p-0.5">
                {(['lump', 'breakup'] as const).map((m) => (
                  <button
                    key={m}
                    onClick={() => set({ pricingMode: m, breakup: m === 'breakup' && q.breakup.length === 0
                      ? state.particulars.map((p) => ({ id: uid(), particular: p.name, amount: p.defaultAmount }))
                      : q.breakup })}
                    className={`rounded-md px-3 py-1.5 text-sm font-medium transition ${
                      q.pricingMode === m ? 'bg-primary text-white' : 'text-muted-foreground hover:bg-muted'
                    }`}
                  >
                    {m === 'lump' ? 'Lump sum' : 'Itemised breakup'}
                  </button>
                ))}
              </div>
            </div>

            {selectedClient && (
              <div className="mt-3 flex flex-wrap items-center justify-between gap-2 rounded-lg border border-primary/25 bg-accent/50 px-3.5 py-2.5 text-xs">
                <div className="flex flex-wrap items-center gap-2">
                  <span className="font-semibold text-foreground">
                    {selectedClient.type === 'B2B' ? selectedClient.businessName || selectedClient.name : selectedClient.name}
                  </span>
                  <span className="text-muted-foreground">·</span>
                  <span className="text-foreground/90">
                    Transport count:{' '}
                    <strong className="font-semibold text-primary">{clientJobsCount}</strong>{' '}
                    {clientJobsCount === 1 ? 'move' : 'moves'}
                    {completedJobsCount > 0 ? ` (${completedJobsCount} completed)` : ''}
                  </span>
                </div>
                <span className="text-muted-foreground">
                  {clientQuotationCount} previous {clientQuotationCount === 1 ? 'quotation' : 'quotations'}
                  {clientJobsCount > 0 ? ' · Eligible for repeat-client discount' : ' · First-time client'}
                </span>
              </div>
            )}

            {q.pricingMode === 'lump' ? (
              <div className="mt-3 max-w-xs">
                <Field label="Total amount (₹)">
                  <TextInput type="number" min={0} value={q.lumpAmount || ''} onChange={(e) => set({ lumpAmount: +e.target.value })} />
                </Field>
              </div>
            ) : (
              <div className="mt-3 space-y-2">
                {q.breakup.map((b) => (
                  <div key={b.id} className="grid grid-cols-12 items-center gap-2">
                    <div className="col-span-7">
                      <TextInput
                        value={b.particular}
                        onChange={(e) => set({ breakup: q.breakup.map((x) => x.id === b.id ? { ...x, particular: e.target.value } : x) })}
                      />
                    </div>
                    <div className="col-span-3">
                      <TextInput
                        type="number" min={0} value={b.amount}
                        onChange={(e) => set({ breakup: q.breakup.map((x) => x.id === b.id ? { ...x, amount: +e.target.value } : x) })}
                      />
                    </div>
                    <div className="col-span-2 text-right">
                      <button
                        onClick={() => set({ breakup: q.breakup.filter((x) => x.id !== b.id) })}
                        className="rounded p-1 text-muted-foreground/80 hover:bg-rose-50 hover:text-rose-600"
                      >
                        <Trash2 className="h-4 w-4" />
                      </button>
                    </div>
                  </div>
                ))}
                <Button variant="secondary" onClick={() => set({ breakup: [...q.breakup, { id: uid(), particular: '', amount: 0 }] })}>
                  <Plus className="h-4 w-4" /> Add charge
                </Button>
              </div>
            )}
            <div className="mt-4 grid gap-4 sm:grid-cols-4">
              <Field label="Per-floor rate (₹)">
                <TextInput type="number" min={0} value={q.perFloorRate} onChange={(e) => set({ perFloorRate: +e.target.value })} />
              </Field>
              <Field label="Discount (₹)">
                <TextInput type="number" min={0} value={q.discount} onChange={(e) => set({ discount: +e.target.value })} />
              </Field>
              <Field label="GST %">
                <TextInput type="number" min={0} value={q.gstPercent} onChange={(e) => set({ gstPercent: +e.target.value })} />
              </Field>
              <Field label="Advance (₹)">
                <TextInput type="number" min={0} value={q.advance} onChange={(e) => set({ advance: +e.target.value })} />
              </Field>
            </div>
            {state.discountPresets.length > 0 && (
              <div className="mt-2.5 flex flex-wrap items-center gap-1.5 text-xs">
                <span className="mr-1 text-muted-foreground">Discount presets:</span>
                {state.discountPresets.map((pct) => {
                  const presetAmount = Math.round(discountBase * (pct / 100));
                  const isActive = discountBase > 0 && q.discount === presetAmount;
                  return (
                    <button
                      key={pct}
                      type="button"
                      disabled={discountBase <= 0}
                      onClick={() => set({ discount: presetAmount })}
                      className={`rounded-full border px-2.5 py-1 font-medium transition disabled:cursor-not-allowed disabled:opacity-40 ${
                        isActive
                          ? 'border-primary bg-primary text-primary-foreground'
                          : 'border-input bg-card text-foreground hover:border-primary/60 hover:bg-accent'
                      }`}
                    >
                      {pct}%{discountBase > 0 ? ` (${formatINR(presetAmount)})` : ''}
                    </button>
                  );
                })}
                {q.discount > 0 && (
                  <button
                    type="button"
                    onClick={() => set({ discount: 0 })}
                    className="rounded-full border border-transparent px-2 py-1 text-muted-foreground transition hover:text-destructive"
                  >
                    Clear
                  </button>
                )}
              </div>
            )}
            <div className="mt-4 rounded-xl bg-muted p-4 text-sm">
              <div className="flex justify-between py-0.5 text-muted-foreground">
                <span>Sub total</span><span>{formatINR(totals.subTotal)}</span>
              </div>
              {totals.floorCharge > 0 && (
                <div className="flex justify-between py-0.5 text-muted-foreground">
                  <span>Floor charges ({totals.floorCount} floors × {formatINR(q.perFloorRate)})</span>
                  <span>{formatINR(totals.floorCharge)}</span>
                </div>
              )}
              {totals.discount > 0 && (
                <div className="flex justify-between py-0.5 text-muted-foreground">
                  <span>Discount</span><span>− {formatINR(totals.discount)}</span>
                </div>
              )}
              <div className="flex justify-between py-0.5 text-muted-foreground">
                <span>GST ({q.gstPercent}%)</span><span>{formatINR(totals.gst)}</span>
              </div>
              <div className="mt-1 flex justify-between border-t border-border pt-2 font-semibold text-foreground">
                <span>Gross total</span><span>{formatINR(totals.gross)}</span>
              </div>
              <div className="flex justify-between py-0.5 text-muted-foreground">
                <span>Balance after advance</span><span>{formatINR(totals.balance)}</span>
              </div>
              <p className="mt-2 text-xs italic text-muted-foreground">{amountInWords(totals.gross)}</p>
            </div>
          </div>
          );
        })()}

        {step === 4 && (
          <div className="space-y-4">
            <Field label="Terms & conditions">
              <TextArea rows={5} value={q.terms} onChange={(e) => set({ terms: e.target.value })} />
            </Field>
            <div className="rounded-xl border border-border bg-muted p-4 text-sm text-foreground/90">
              <h3 className="text-sm font-semibold text-foreground">Review</h3>
              <div className="mt-2 grid gap-1 sm:grid-cols-2">
                <span>Client: {(() => {
                  const c = state.clients.find((x) => x.id === q.clientId);
                  return c ? (c.type === 'B2B' ? c.businessName : c.name) : '—';
                })()}</span>
                <span>Move: {q.fromCity || '—'} → {q.toCity || '—'}</span>
                <span>Schedule: {q.movementDate ? `${formatDate(q.movementDate)}${q.movementStartTime ? ` · ${q.movementStartTime}` : ''}${q.movementEndTime ? ` – ${q.movementEndTime}` : ''}` : '—'}</span>
                <span>Total CFT: {cft.toFixed(1)}</span>
                <span>Vehicle: {q.vehicleName || '—'}</span>
                <span>Supervisor: {(() => {
                  const s = state.employees.find((e) => e.id === q.supervisorId);
                  return s ? `${s.name} (${s.phone})` : '—';
                })()}</span>
                <span>Gross total: {formatINR(totals.gross)}</span>
                <span>Advance: {formatINR(q.advance)} · Balance: {formatINR(totals.balance)}</span>
              </div>
            </div>
          </div>
        )}
      </div>

      {error && <p className="rounded-lg bg-rose-50 px-4 py-2 text-sm text-rose-700">{error}</p>}
      <div className="mt-5 flex items-center justify-between border-t border-border pt-4">
        <Button variant="secondary" onClick={onClose}>Cancel</Button>
        <div className="flex gap-2">
          {step > 0 && (
            <Button variant="secondary" onClick={() => { setError(''); setStep((s) => s - 1); }}>
              Previous
            </Button>
          )}
          {step < wizardSteps.length - 1 ? (
            <Button onClick={next}>Next</Button>
          ) : (
            <Button onClick={save}>{q.id ? 'Save quotation' : 'Create quotation'}</Button>
          )}
        </div>
      </div>
    </Modal>
  );
}
