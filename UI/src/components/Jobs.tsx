import { useEffect, useMemo, useState } from 'react';
import type { Job, Payment } from '../types';
import { useStore, jobStatusFlow } from '../store';
import { formatINR, uid, formatDate } from '../lib';
import { Badge, Button, EmptyState, Field, Modal, Pagination, Select, TextInput } from './ui';
import { paymentModes } from '../demo';
import { Plus } from 'lucide-react';

export default function Jobs() {
  const { state, updateJob } = useStore();
  const [statusFilter, setStatusFilter] = useState('All');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [editing, setEditing] = useState<Job | null>(null);

  const clientName = (id: string) => {
    const c = state.clients.find((x) => x.id === id);
    return c ? (c.type === 'B2B' ? c.businessName : c.name) : '—';
  };

  const filtered = useMemo(
    () => state.jobs.filter((j) => statusFilter === 'All' || j.status === statusFilter),
    [state.jobs, statusFilter]
  );

  useEffect(() => {
    setPage(1);
  }, [statusFilter]);

  const totalPages = Math.max(1, Math.ceil(filtered.length / pageSize));
  const safePage = Math.min(page, totalPages);
  const paginatedJobs = useMemo(
    () => filtered.slice((safePage - 1) * pageSize, safePage * pageSize),
    [filtered, safePage, pageSize]
  );

  const pending = state.jobs.filter((j) => j.status === 'Pending').length;
  const confirmed = state.jobs.filter((j) => j.status === 'Confirmed').length;
  const balanceDue = state.jobs.reduce(
    (s, j) => s + (j.amount - j.payments.reduce((p, x) => p + x.amount, j.advance)), 0
  );

  return (
    <div>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold text-foreground">Jobs</h1>
          <p className="text-sm text-muted-foreground">Move tracking and payments</p>
        </div>
        <Select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)} className="w-full sm:w-44">
          {['All', ...jobStatusFlow].map((s) => <option key={s}>{s}</option>)}
        </Select>
      </div>

      <div className="mt-4 grid gap-4 sm:grid-cols-3">
        <StatCard label="Pending" value={String(pending)} />
        <StatCard label="Confirmed" value={String(confirmed)} />
        <StatCard label="Balance due" value={formatINR(Math.max(0, balanceDue))} />
      </div>

      <div className="mt-4 overflow-hidden rounded-xl border border-border bg-card">
        {filtered.length === 0 ? (
          <div className="p-6"><EmptyState title="No jobs" hint="Confirm a quotation to create a job." /></div>
        ) : (
          <>
          <div className="overflow-x-auto">
          <table className="w-full min-w-[680px] text-left text-sm">
            <thead className="bg-muted text-xs uppercase tracking-wide text-muted-foreground">
              <tr>
                <th className="px-5 py-3 font-medium">Job</th>
                <th className="px-5 py-3 font-medium">Client</th>
                <th className="px-5 py-3 font-medium">Route</th>
                <th className="px-5 py-3 font-medium">Movement date</th>
                <th className="px-5 py-3 font-medium">Balance</th>
                <th className="px-5 py-3 font-medium">Status</th>
                <th className="px-5 py-3" />
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {paginatedJobs.map((j) => {
                const paid = j.payments.reduce((p, x) => p + x.amount, j.advance);
                const bal = j.amount - paid;
                return (
                  <tr key={j.id} className="hover:bg-muted transition-colors">
                    <td className="px-5 py-3 font-medium text-primary">{j.number}</td>
                    <td className="px-5 py-3 text-foreground/90">{clientName(j.clientId)}</td>
                    <td className="px-5 py-3 text-muted-foreground">{j.fromAddress.split(',')[0]} → {j.toAddress.split(',')[0]}</td>
                    <td className="px-5 py-3 text-muted-foreground">{formatDate(j.movementDate)}</td>
                    <td className={`px-5 py-3 font-medium ${bal > 0 ? 'text-rose-600' : 'text-emerald-600'}`}>
                      {formatINR(Math.max(0, bal))}
                    </td>
                    <td className="px-5 py-3">
                      <Badge color={j.status === 'Completed' ? 'green' : j.status === 'Cancelled' ? 'red' : 'amber'}>{j.status}</Badge>
                    </td>
                    <td className="px-5 py-3 text-right">
                      <Button variant="ghost" onClick={() => setEditing({ ...j, payments: [...j.payments] })}>Manage</Button>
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

      <Modal open={!!editing} title={`Job ${editing?.number ?? ''}`} onClose={() => setEditing(null)} wide>
        {editing && (
          <JobForm
            job={editing}
            onChange={setEditing}
            onSave={() => { updateJob(editing); setEditing(null); }}
          />
        )}
      </Modal>
    </div>
  );
}

export function StatCard({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-xl border border-border bg-card p-5">
      <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground/80">{label}</p>
      <p className="mt-1 text-2xl font-semibold text-foreground">{value}</p>
    </div>
  );
}

function JobForm({ job, onChange, onSave }: { job: Job; onChange: (j: Job) => void; onSave: () => void }) {
  const { state } = useStore();
  const [statusError, setStatusError] = useState('');
  const j = job;
  const paid = j.payments.reduce((p, x) => p + x.amount, j.advance);
  const balance = j.amount - paid;

  const updateJobWithAutoStatus = (next: Job) => {
    if (next.status !== 'Cancelled' && next.amount > 0) {
      const nextPaid = next.payments.reduce((p, x) => p + x.amount, next.advance);
      const nextBalance = next.amount - nextPaid;
      if (nextBalance <= 0) {
        next = { ...next, status: 'Completed' };
        setStatusError('');
      } else if (next.status === 'Completed') {
        next = { ...next, status: nextPaid > 0 ? 'In Progress' : 'Confirmed' };
        setStatusError('');
      }
    }
    onChange(next);
  };

  const addPayment = (prefillAmount = 0) => {
    const p: Payment = {
      id: uid(),
      date: new Date().toISOString().slice(0, 10),
      amount: prefillAmount,
      mode: 'Cash',
      reference: prefillAmount > 0 ? 'Balance settlement' : '',
    };
    updateJobWithAutoStatus({ ...j, payments: [...j.payments, p] });
  };

  const handleStatusChange = (nextStatus: Job['status']) => {
    if (nextStatus === 'Completed' && balance > 0) {
      setStatusError(`Clear the remaining balance (${formatINR(balance)}) before marking this job Completed.`);
      return;
    }
    setStatusError('');
    onChange({ ...j, status: nextStatus });
  };

  const handleSave = () => {
    if (j.status === 'Completed' && balance > 0) {
      setStatusError(`Cannot save as Completed while balance due is ${formatINR(balance)}.`);
      return;
    }
    setStatusError('');
    onSave();
  };

  return (
    <div className="space-y-5">
      <div className="grid gap-4 sm:grid-cols-3">
        <Field label="Amount (₹)">
          <TextInput type="number" value={j.amount} onChange={(e) => updateJobWithAutoStatus({ ...j, amount: +e.target.value })} />
        </Field>
        <Field label="Advance (₹)">
          <TextInput type="number" value={j.advance} onChange={(e) => updateJobWithAutoStatus({ ...j, advance: +e.target.value })} />
        </Field>
        <Field label="Balance">
          <div className={`rounded-lg px-3 py-2 text-sm font-semibold ${balance > 0 ? 'bg-rose-50 text-rose-700 dark:bg-rose-950/40 dark:text-rose-300' : 'bg-emerald-50 text-emerald-700 dark:bg-emerald-950/40 dark:text-emerald-300'}`}>
            {formatINR(Math.max(0, balance))}
          </div>
        </Field>
        <Field label="Supervisor">
          <Select value={j.supervisor} onChange={(e) => onChange({ ...j, supervisor: e.target.value })}>
            <option value="">Assign…</option>
            {state.employees.map((e) => <option key={e.id} value={e.name}>{e.name} — {e.designation}</option>)}
          </Select>
        </Field>
        <Field label="Status" error={statusError || (balance > 0 ? 'Auto-completes when balance reaches ₹0' : undefined)}>
          <Select value={j.status} onChange={(e) => handleStatusChange(e.target.value as Job['status'])}>
            {jobStatusFlow.map((s) => (
              <option key={s} value={s} disabled={s === 'Completed' && balance > 0}>
                {s}{s === 'Completed' && balance > 0 ? ' (Balance due)' : ''}
              </option>
            ))}
          </Select>
        </Field>
        <Field label="Vehicle">
          <Select value={j.vehicleName} onChange={(e) => onChange({ ...j, vehicleName: e.target.value })}>
            <option value="">Select…</option>
            {state.vehicles.map((v) => <option key={v.id} value={v.name}>{v.name}</option>)}
          </Select>
        </Field>
      </div>

      <div>
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h3 className="text-sm font-semibold text-foreground">Payments</h3>
          <div className="flex flex-wrap items-center gap-2">
            {balance > 0 && (
              <Button variant="secondary" onClick={() => addPayment(balance)}>
                Complete payment ({formatINR(balance)})
              </Button>
            )}
            <Button variant="secondary" onClick={() => addPayment(0)}>
              <Plus className="h-4 w-4" /> Add payment
            </Button>
          </div>
        </div>
        <div className="mt-3 space-y-2">
          {j.payments.map((p) => (
            <div key={p.id} className="grid grid-cols-2 items-center gap-2 rounded-lg border border-border bg-muted/30 p-2 sm:grid-cols-12 sm:border-0 sm:bg-transparent sm:p-0">
              <TextInput type="date" className="col-span-1 sm:col-span-3" value={p.date}
                onChange={(e) => updateJobWithAutoStatus({ ...j, payments: j.payments.map((x) => x.id === p.id ? { ...x, date: e.target.value } : x) })} />
              <TextInput type="number" className="col-span-1 sm:col-span-3" placeholder="Amount" value={p.amount || ''}
                onChange={(e) => updateJobWithAutoStatus({ ...j, payments: j.payments.map((x) => x.id === p.id ? { ...x, amount: +e.target.value } : x) })} />
              <div className="col-span-1 sm:col-span-3">
                <Select value={p.mode}
                  onChange={(e) => updateJobWithAutoStatus({ ...j, payments: j.payments.map((x) => x.id === p.id ? { ...x, mode: e.target.value } : x) })}>
                  {paymentModes.map((m) => <option key={m}>{m}</option>)}
                </Select>
              </div>
              <TextInput className="col-span-1 sm:col-span-2" placeholder="Reference" value={p.reference}
                onChange={(e) => updateJobWithAutoStatus({ ...j, payments: j.payments.map((x) => x.id === p.id ? { ...x, reference: e.target.value } : x) })} />
              <div className="col-span-2 text-right sm:col-span-1">
                <button
                  onClick={() => updateJobWithAutoStatus({ ...j, payments: j.payments.filter((x) => x.id !== p.id) })}
                  className="text-muted-foreground/80 hover:text-rose-600"
                >✕</button>
              </div>
            </div>
          ))}
          {j.payments.length === 0 && <p className="text-sm text-muted-foreground">No payments recorded yet. The advance counts separately.</p>}
        </div>
      </div>

      <div className="flex justify-end gap-2 border-t border-border pt-4">
        <Button onClick={handleSave}>Save job</Button>
      </div>
    </div>
  );
}
