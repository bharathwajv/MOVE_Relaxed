import { useStore } from '../store';
import { formatINR, formatDate } from '../lib';
import { StatCard } from './Jobs';
import { useMemo } from 'react';

export default function Dashboard({ onNavigate }: { onNavigate: (tab: string) => void }) {
  const { state } = useStore();

  const thisMonth = useMemo(() => {
    const now = new Date();
    return state.quotations.filter((q) => {
      const d = new Date(q.createdAt);
      return d.getMonth() === now.getMonth() && d.getFullYear() === now.getFullYear();
    }).length;
  }, [state.quotations]);

  const upcoming = useMemo(() => {
    const in7 = new Date();
    in7.setDate(in7.getDate() + 7);
    return state.jobs.filter((j) => {
      const d = new Date(j.movementDate);
      return d >= new Date() && d <= in7 && j.status !== 'Cancelled';
    });
  }, [state.jobs]);

  const outstanding = state.jobs.reduce((s, j) => {
    const paid = j.payments.reduce((p, x) => p + x.amount, j.advance);
    return s + Math.max(0, j.amount - paid);
  }, 0);

  const firstChecklist = [
    { label: 'Add your logo', done: !!state.company.website },
    { label: 'Add vehicle types', done: state.vehicles.length > 0 },
    { label: 'Add bank details', done: !!state.bank.accountNumber },
    { label: 'Add terms & conditions', done: state.termsSets.length > 0 },
  ];

  return (
    <div>
      <h1 className="text-xl font-semibold text-slate-900">Dashboard</h1>
      <p className="text-sm text-slate-500">Snapshot of {state.company.name}</p>

      <div className="mt-4 grid gap-4 sm:grid-cols-2 lg:grid-cols-5">
        <StatCard label="Clients" value={String(state.clients.length)} />
        <StatCard label="Quotations this month" value={String(thisMonth)} />
        <StatCard label="Confirmed jobs" value={String(state.jobs.filter((j) => j.status === 'Confirmed' || j.status === 'In Progress').length)} />
        <StatCard label="Upcoming moves (7d)" value={String(upcoming.length)} />
        <StatCard label="Outstanding balance" value={formatINR(outstanding)} />
      </div>

      <div className="mt-6 grid gap-6 lg:grid-cols-2">
        <section className="rounded-xl border border-slate-200 bg-white p-5">
          <h2 className="text-sm font-semibold text-slate-800">Upcoming movements</h2>
          {upcoming.length === 0 ? (
            <p className="mt-3 text-sm text-slate-500">No moves scheduled in the next 7 days.</p>
          ) : (
            <ul className="mt-3 divide-y divide-slate-100">
              {upcoming.map((j) => (
                <li key={j.id} className="flex items-center justify-between py-2.5 text-sm">
                  <span className="font-medium text-slate-700">{j.number} · {j.fromAddress.split(',')[0]} → {j.toAddress.split(',')[0]}</span>
                  <span className="text-slate-500">{formatDate(j.movementDate)}</span>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="rounded-xl border border-slate-200 bg-white p-5">
          <h2 className="text-sm font-semibold text-slate-800">Setup checklist</h2>
          <ul className="mt-3 space-y-2">
            {firstChecklist.map((c) => (
              <li key={c.label} className="flex items-center gap-2 text-sm">
                <span className={`flex h-4 w-4 items-center justify-center rounded-full text-[10px] text-white ${c.done ? 'bg-emerald-500' : 'bg-slate-300'}`}>
                  {c.done ? '✓' : ''}
                </span>
                <span className={c.done ? 'text-slate-400 line-through' : 'text-slate-700'}>{c.label}</span>
              </li>
            ))}
          </ul>
          <button onClick={() => onNavigate('Admin')} className="mt-4 text-sm font-medium text-teal-700 hover:underline">
            Go to admin configuration →
          </button>
        </section>
      </div>
    </div>
  );
}
