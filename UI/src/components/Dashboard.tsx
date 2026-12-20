import { useMemo } from 'react';
import {
  ArrowRight,
  CalendarClock,
  CheckCircle2,
  Circle,
  FilePlus2,
  FileText,
  IndianRupee,
  PackageCheck,
  Settings,
  Truck,
  UserPlus,
  Users,
} from 'lucide-react';
import { useStore } from '../store';
import { formatDate, formatINR, quotationTotals } from '../lib';
import { Badge, Button } from './ui';
import { PDF_THEME_OPTIONS } from '@/lib/pdf-engine';

export default function Dashboard({ onNavigate }: { onNavigate: (tab: string) => void }) {
  const { state } = useStore();

  const stats = useMemo(() => {
    const now = new Date();
    const b2bCount = state.clients.filter((c) => c.type === 'B2B').length;
    const b2cCount = state.clients.length - b2bCount;

    const quotesThisMonth = state.quotations.filter((q) => {
      const d = new Date(q.createdAt || q.date);
      return d.getMonth() === now.getMonth() && d.getFullYear() === now.getFullYear();
    }).length;

    const pendingQuotes = state.quotations.filter((q) => q.status === 'Pending').length;
    const confirmedQuotes = state.quotations.filter((q) => q.status === 'Confirmed').length;
    const lostQuotes = state.quotations.filter((q) => q.status === 'Cancelled' || q.status === 'Lost').length;
    const totalQuoteValue = state.quotations.reduce((s, q) => s + quotationTotals(q).gross, 0);
    const conversionPct =
      state.quotations.length > 0 ? Math.round((confirmedQuotes / state.quotations.length) * 100) : 0;

    const activeJobs = state.jobs.filter(
      (j) => j.status === 'Confirmed' || j.status === 'In Progress'
    ).length;
    const totalJobValue = state.jobs.reduce((s, j) => s + j.amount, 0);
    const collected = state.jobs.reduce(
      (s, j) => s + j.payments.reduce((p, x) => p + x.amount, j.advance),
      0
    );
    const outstanding = Math.max(0, totalJobValue - collected);
    const collectionPct = totalJobValue > 0 ? Math.min(100, Math.round((collected / totalJobValue) * 100)) : 0;

    return {
      b2bCount,
      b2cCount,
      quotesThisMonth,
      pendingQuotes,
      confirmedQuotes,
      lostQuotes,
      totalQuoteValue,
      conversionPct,
      activeJobs,
      totalJobValue,
      collected,
      outstanding,
      collectionPct,
    };
  }, [state.clients, state.quotations, state.jobs]);

  const upcoming = useMemo(() => {
    const start = new Date();
    start.setHours(0, 0, 0, 0);
    const in14 = new Date(start);
    in14.setDate(in14.getDate() + 14);
    return state.jobs
      .filter((j) => {
        if (!j.movementDate || j.status === 'Cancelled') return false;
        const d = new Date(j.movementDate);
        return d >= start && d <= in14;
      })
      .sort((a, b) => a.movementDate.localeCompare(b.movementDate));
  }, [state.jobs]);

  const recentQuotations = useMemo(
    () =>
      [...state.quotations]
        .sort((a, b) => (b.createdAt || b.date).localeCompare(a.createdAt || a.date))
        .slice(0, 5),
    [state.quotations]
  );

  const clientName = (id: string) => {
    const c = state.clients.find((x) => x.id === id);
    return c ? (c.type === 'B2B' ? c.businessName || c.name : c.name) : '—';
  };

  const checklist = [
    { label: 'Upload company logo (for PDFs)', done: !!state.company.logoUrl, tab: 'Admin' },
    { label: 'Configure vehicle types', done: state.vehicles.filter((v) => v.active).length > 0, tab: 'Admin' },
    { label: 'Add bank & UPI details', done: !!state.bank.accountNumber, tab: 'Admin' },
    { label: 'Set default terms & conditions', done: state.termsSets.length > 0, tab: 'Admin' },
    { label: 'Add supervisors / staff', done: state.employees.length > 0, tab: 'Admin' },
  ];
  const completedCount = checklist.filter((c) => c.done).length;
  const setupPct = Math.round((completedCount / checklist.length) * 100);

  const activeThemeLabel =
    PDF_THEME_OPTIONS.find((t) => t.id === state.pdfSettings.theme)?.label ?? state.pdfSettings.theme;

  return (
    <div className="space-y-6">
      {/* Header Banner */}
      <div className="flex flex-wrap items-center justify-between gap-4 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
        <div className="flex items-center gap-3.5">
          {state.company.logoUrl ? (
            <div className="flex h-12 w-16 shrink-0 items-center justify-center overflow-hidden rounded-xl border border-slate-200 bg-slate-50 p-1">
              <img src={state.company.logoUrl} alt={state.company.name} className="max-h-10 max-w-14 object-contain" />
            </div>
          ) : (
            <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-xl bg-teal-700 text-white">
              <Truck className="h-6 w-6" />
            </div>
          )}
          <div>
            <h1 className="text-xl font-semibold text-slate-900">{state.company.name}</h1>
            <p className="text-xs text-slate-500">
              {state.company.city}, {state.company.state} · GSTIN: {state.company.gstin || 'Not set'} · PDF Theme: {activeThemeLabel}
            </p>
          </div>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <Button variant="secondary" onClick={() => onNavigate('Clients')}>
            <UserPlus className="h-4 w-4" /> Clients
          </Button>
          <Button onClick={() => onNavigate('Quotations')}>
            <FilePlus2 className="h-4 w-4" /> New quotation
          </Button>
        </div>
      </div>

      {/* KPI Grid */}
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <KpiCard
          label="Total Clients"
          value={String(state.clients.length)}
          sub={`${stats.b2bCount} B2B · ${stats.b2cCount} B2C`}
          icon={Users}
          tone="sky"
          onClick={() => onNavigate('Clients')}
        />
        <KpiCard
          label="Quotations (Month)"
          value={String(stats.quotesThisMonth)}
          sub={`${stats.pendingQuotes} pending · ${formatINR(stats.totalQuoteValue)} value`}
          icon={FileText}
          tone="teal"
          onClick={() => onNavigate('Quotations')}
        />
        <KpiCard
          label="Active Jobs"
          value={String(stats.activeJobs)}
          sub={`${upcoming.length} upcoming in next 14d`}
          icon={PackageCheck}
          tone="amber"
          onClick={() => onNavigate('Jobs')}
        />
        <KpiCard
          label="Outstanding Balance"
          value={formatINR(stats.outstanding)}
          sub={`${stats.collectionPct}% collected of ${formatINR(stats.totalJobValue)}`}
          icon={IndianRupee}
          tone={stats.outstanding > 0 ? 'rose' : 'emerald'}
          onClick={() => onNavigate('Jobs')}
        />
      </div>

      {/* Main Content Grid */}
      <div className="grid gap-6 lg:grid-cols-3">
        {/* Left 2 Columns */}
        <div className="space-y-6 lg:col-span-2">
          {/* Quotation Pipeline */}
          <section className="rounded-xl border border-slate-200 bg-white p-5">
            <div className="flex items-center justify-between">
              <div>
                <h2 className="text-sm font-semibold text-slate-900">Quotation Pipeline</h2>
                <p className="text-xs text-slate-500">Status breakdown across {state.quotations.length} quotations</p>
              </div>
              <span className="rounded-full bg-teal-50 px-2.5 py-1 text-xs font-semibold text-teal-800">
                {stats.conversionPct}% conversion
              </span>
            </div>
            <div className="mt-4 grid gap-4 sm:grid-cols-3">
              <PipelineBar
                label="Pending"
                count={stats.pendingQuotes}
                total={state.quotations.length}
                barClass="bg-amber-500"
              />
              <PipelineBar
                label="Confirmed"
                count={stats.confirmedQuotes}
                total={state.quotations.length}
                barClass="bg-emerald-500"
              />
              <PipelineBar
                label="Cancelled / Lost"
                count={stats.lostQuotes}
                total={state.quotations.length}
                barClass="bg-rose-500"
              />
            </div>
          </section>

          {/* Recent Quotations */}
          <section className="overflow-hidden rounded-xl border border-slate-200 bg-white">
            <div className="flex items-center justify-between border-b border-slate-100 px-5 py-4">
              <h2 className="text-sm font-semibold text-slate-900">Recent Quotations</h2>
              <button
                onClick={() => onNavigate('Quotations')}
                className="inline-flex items-center gap-1 text-xs font-medium text-teal-700 hover:underline"
              >
                View all <ArrowRight className="h-3.5 w-3.5" />
              </button>
            </div>
            {recentQuotations.length === 0 ? (
              <p className="px-5 py-6 text-sm text-slate-500">No quotations created yet.</p>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500">
                    <tr>
                      <th className="px-5 py-2.5 font-medium">Number</th>
                      <th className="px-5 py-2.5 font-medium">Client</th>
                      <th className="px-5 py-2.5 font-medium">Route</th>
                      <th className="px-5 py-2.5 font-medium text-right">Amount</th>
                      <th className="px-5 py-2.5 font-medium">Status</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {recentQuotations.map((q) => (
                      <tr key={q.id} className="hover:bg-slate-50">
                        <td className="px-5 py-2.5 font-medium text-teal-800">{q.number || '—'}</td>
                        <td className="px-5 py-2.5 text-slate-700">{clientName(q.clientId)}</td>
                        <td className="px-5 py-2.5 text-slate-600">{q.fromCity || '—'} → {q.toCity || '—'}</td>
                        <td className="px-5 py-2.5 text-right font-medium text-slate-800">
                          {formatINR(quotationTotals(q).gross)}
                        </td>
                        <td className="px-5 py-2.5">
                          <Badge color={q.status === 'Confirmed' ? 'green' : q.status === 'Pending' ? 'amber' : 'red'}>
                            {q.status}
                          </Badge>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>

          {/* Upcoming Movements */}
          <section className="rounded-xl border border-slate-200 bg-white p-5">
            <div className="flex items-center justify-between">
              <div className="flex items-center gap-2">
                <CalendarClock className="h-4 w-4 text-teal-700" />
                <h2 className="text-sm font-semibold text-slate-900">Upcoming Movements (Next 14 Days)</h2>
              </div>
              <button
                onClick={() => onNavigate('Jobs')}
                className="inline-flex items-center gap-1 text-xs font-medium text-teal-700 hover:underline"
              >
                Manage jobs <ArrowRight className="h-3.5 w-3.5" />
              </button>
            </div>
            {upcoming.length === 0 ? (
              <p className="mt-3 text-sm text-slate-500">No moves scheduled in the next 14 days.</p>
            ) : (
              <ul className="mt-3 divide-y divide-slate-100">
                {upcoming.map((j) => (
                  <li key={j.id} className="flex flex-wrap items-center justify-between gap-2 py-3 text-sm">
                    <div>
                      <p className="font-medium text-slate-800">
                        {j.number} · {clientName(j.clientId)}
                      </p>
                      <p className="text-xs text-slate-500">
                        {j.fromAddress.split(',')[0]} → {j.toAddress.split(',')[0]}
                        {j.vehicleName ? ` · ${j.vehicleName}` : ''}
                        {j.supervisor ? ` · Sup: ${j.supervisor}` : ''}
                      </p>
                    </div>
                    <div className="flex items-center gap-2">
                      <Badge color={j.status === 'In Progress' ? 'blue' : 'amber'}>{j.status}</Badge>
                      <span className="text-xs font-medium text-slate-600">{formatDate(j.movementDate)}</span>
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </div>

        {/* Right Column */}
        <div className="space-y-6">
          {/* Collections Summary */}
          <section className="rounded-xl border border-slate-200 bg-white p-5">
            <h2 className="text-sm font-semibold text-slate-900">Collections Overview</h2>
            <p className="mt-0.5 text-xs text-slate-500">Advance + recorded job payments</p>
            <div className="mt-4 h-2.5 w-full overflow-hidden rounded-full bg-slate-100">
              <div
                className="h-full rounded-full bg-emerald-500 transition-all"
                style={{ width: `${stats.collectionPct}%` }}
              />
            </div>
            <div className="mt-3 space-y-2 text-sm">
              <div className="flex justify-between text-slate-600">
                <span>Total job value</span>
                <span className="font-medium text-slate-800">{formatINR(stats.totalJobValue)}</span>
              </div>
              <div className="flex justify-between text-slate-600">
                <span>Collected</span>
                <span className="font-medium text-emerald-700">{formatINR(stats.collected)}</span>
              </div>
              <div className="flex justify-between border-t border-slate-100 pt-2 text-slate-700">
                <span className="font-medium">Balance due</span>
                <span className="font-semibold text-rose-600">{formatINR(stats.outstanding)}</span>
              </div>
            </div>
          </section>

          {/* Setup Checklist */}
          <section className="rounded-xl border border-slate-200 bg-white p-5">
            <div className="flex items-center justify-between">
              <h2 className="text-sm font-semibold text-slate-900">Admin Setup Checklist</h2>
              <span className="text-xs font-semibold text-teal-700">{setupPct}%</span>
            </div>
            <div className="mt-2 h-1.5 w-full overflow-hidden rounded-full bg-slate-100">
              <div
                className="h-full rounded-full bg-teal-600 transition-all"
                style={{ width: `${setupPct}%` }}
              />
            </div>
            <ul className="mt-3.5 space-y-2.5">
              {checklist.map((item) => (
                <li key={item.label} className="flex items-center gap-2 text-xs">
                  {item.done ? (
                    <CheckCircle2 className="h-4 w-4 shrink-0 text-emerald-500" />
                  ) : (
                    <Circle className="h-4 w-4 shrink-0 text-slate-300" />
                  )}
                  <span className={item.done ? 'text-slate-400 line-through' : 'text-slate-700 font-medium'}>
                    {item.label}
                  </span>
                </li>
              ))}
            </ul>
            <button
              onClick={() => onNavigate('Admin')}
              className="mt-4 inline-flex items-center gap-1.5 text-xs font-medium text-teal-700 hover:underline"
            >
              <Settings className="h-3.5 w-3.5" /> Open admin configuration →
            </button>
          </section>

          {/* Config Snapshot */}
          <section className="rounded-xl border border-slate-200 bg-white p-5">
            <h2 className="text-sm font-semibold text-slate-900">Configuration Snapshot</h2>
            <dl className="mt-3 grid grid-cols-2 gap-3 text-xs">
              <div className="rounded-lg bg-slate-50 p-2.5">
                <dt className="text-slate-500">Vehicles</dt>
                <dd className="mt-0.5 text-sm font-semibold text-slate-800">
                  {state.vehicles.filter((v) => v.active).length} active
                </dd>
              </div>
              <div className="rounded-lg bg-slate-50 p-2.5">
                <dt className="text-slate-500">Inventory items</dt>
                <dd className="mt-0.5 text-sm font-semibold text-slate-800">
                  {state.items.filter((i) => i.active).length} items
                </dd>
              </div>
              <div className="rounded-lg bg-slate-50 p-2.5">
                <dt className="text-slate-500">Default GST</dt>
                <dd className="mt-0.5 text-sm font-semibold text-slate-800">{state.gstPercent}%</dd>
              </div>
              <div className="rounded-lg bg-slate-50 p-2.5">
                <dt className="text-slate-500">Floor rate</dt>
                <dd className="mt-0.5 text-sm font-semibold text-slate-800">{formatINR(state.perFloorRate)}</dd>
              </div>
            </dl>
          </section>
        </div>
      </div>
    </div>
  );
}

function KpiCard({
  label,
  value,
  sub,
  icon: Icon,
  tone,
  onClick,
}: {
  label: string;
  value: string;
  sub: string;
  icon: React.ComponentType<{ className?: string }>;
  tone: 'sky' | 'teal' | 'amber' | 'rose' | 'emerald';
  onClick: () => void;
}) {
  const tones = {
    sky: 'bg-sky-50 text-sky-700',
    teal: 'bg-teal-50 text-teal-700',
    amber: 'bg-amber-50 text-amber-700',
    rose: 'bg-rose-50 text-rose-700',
    emerald: 'bg-emerald-50 text-emerald-700',
  };

  return (
    <button
      type="button"
      onClick={onClick}
      className="group rounded-xl border border-slate-200 bg-white p-5 text-left transition hover:border-teal-300 hover:shadow-sm"
    >
      <div className="flex items-start justify-between gap-2">
        <p className="text-xs font-medium uppercase tracking-wide text-slate-500">{label}</p>
        <span className={`rounded-lg p-2 ${tones[tone]}`}>
          <Icon className="h-4 w-4" />
        </span>
      </div>
      <p className="mt-2 text-2xl font-semibold text-slate-900">{value}</p>
      <p className="mt-1 text-xs text-slate-500 group-hover:text-slate-600">{sub}</p>
    </button>
  );
}

function PipelineBar({
  label,
  count,
  total,
  barClass,
}: {
  label: string;
  count: number;
  total: number;
  barClass: string;
}) {
  const pct = total > 0 ? Math.round((count / total) * 100) : 0;
  return (
    <div className="rounded-lg bg-slate-50 p-3">
      <div className="flex items-baseline justify-between">
        <span className="text-xs font-medium text-slate-600">{label}</span>
        <span className="text-sm font-semibold text-slate-900">{count}</span>
      </div>
      <div className="mt-2 h-1.5 w-full overflow-hidden rounded-full bg-slate-200">
        <div className={`h-full rounded-full ${barClass}`} style={{ width: `${pct}%` }} />
      </div>
      <p className="mt-1 text-[11px] text-slate-500">{pct}% of total</p>
    </div>
  );
}
