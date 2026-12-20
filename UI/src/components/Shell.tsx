import { useState } from 'react';
import type { ReactNode } from 'react';
import {
  Truck, LayoutDashboard, Users, FileText, PackageCheck, Settings, LogOut, Menu, X,
} from 'lucide-react';
import { useStore } from '../store';

const nav = [
  { key: 'Dashboard', icon: LayoutDashboard },
  { key: 'Clients', icon: Users },
  { key: 'Quotations', icon: FileText },
  { key: 'Jobs', icon: PackageCheck },
  { key: 'Admin', icon: Settings },
];

export default function Shell({
  tab,
  onNavigate,
  onLogout,
  children,
}: {
  tab: string;
  onNavigate: (t: string) => void;
  onLogout: () => void;
  children: ReactNode;
}) {
  const { state } = useStore();
  const [open, setOpen] = useState(false);

  const sidebar = (
    <div className="flex h-full w-60 flex-col bg-teal-900 text-teal-50">
      <div className="flex items-center gap-2.5 px-5 py-5">
        <Truck className="h-6 w-6" />
        <span className="font-semibold">MoveRelaxed</span>
      </div>
      <div className="px-5 pb-4">
        <p className="truncate text-xs font-medium text-teal-200">{state.company.name}</p>
      </div>
      <nav className="flex-1 space-y-1 overflow-y-auto px-3">
        {nav.map(({ key, icon: Icon }) => (
          <button
            key={key}
            onClick={() => { onNavigate(key); setOpen(false); }}
            className={`flex w-full items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition ${
              tab === key ? 'bg-teal-700 text-white' : 'text-teal-100 hover:bg-teal-800'
            }`}
          >
            <Icon className="h-4 w-4" /> {key}
          </button>
        ))}
      </nav>
      <div className="shrink-0 border-t border-teal-800/80 p-3">
        <button
          onClick={onLogout}
          className="flex w-full items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium text-teal-200 transition hover:bg-teal-800 hover:text-white"
        >
          <LogOut className="h-4 w-4" /> Sign out
        </button>
      </div>
    </div>
  );

  return (
    <div className="flex min-h-screen bg-slate-100">
      <aside className="hidden lg:sticky lg:top-0 lg:block lg:h-screen lg:shrink-0">{sidebar}</aside>
      {open && (
        <div className="fixed inset-0 z-40 lg:hidden">
          <div className="absolute inset-0 bg-slate-900/50" onClick={() => setOpen(false)} />
          <div className="absolute inset-y-0 left-0">{sidebar}</div>
        </div>
      )}
      <div className="flex-1">
        <header className="flex items-center gap-3 border-b border-slate-200 bg-white px-4 py-3 lg:hidden">
          <button onClick={() => setOpen(!open)} className="rounded-lg p-2 text-slate-600 hover:bg-slate-100">
            {open ? <X className="h-5 w-5" /> : <Menu className="h-5 w-5" />}
          </button>
          <span className="font-semibold text-slate-900">MoveRelaxed</span>
        </header>
        <main className="mx-auto max-w-6xl p-4 sm:p-8">{children}</main>
      </div>
    </div>
  );
}
