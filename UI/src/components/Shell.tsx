import { useState } from 'react';
import type { ReactNode } from 'react';
import {
  Truck, LayoutDashboard, Users, FileText, PackageCheck, Settings, LogOut, Menu, X, Sun, Moon,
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
  const { state, saveAppTheme } = useStore();
  const [open, setOpen] = useState(false);

  const toggleMode = () =>
    saveAppTheme({
      ...state.appTheme,
      mode: state.appTheme.mode === 'dark' ? 'light' : 'dark',
    });

  const sidebar = (
    <div className="flex h-full w-60 flex-col bg-sidebar text-sidebar-foreground transition-colors">
      <div className="flex items-center gap-2.5 px-5 py-5">
        <Truck className="h-6 w-6" />
        <span className="font-semibold">MoveRelaxed</span>
      </div>
      <div className="px-5 pb-4">
        <p className="truncate text-xs font-medium text-sidebar-muted">{state.company.name}</p>
      </div>
      <nav className="flex-1 space-y-1 overflow-y-auto px-3">
        {nav.map(({ key, icon: Icon }) => (
          <button
            key={key}
            onClick={() => { onNavigate(key); setOpen(false); }}
            className={`flex w-full items-center gap-3 rounded-md px-3 py-2.5 text-sm font-medium transition-colors ${
              tab === key
                ? 'bg-sidebar-accent text-sidebar-accent-foreground'
                : 'text-sidebar-foreground/85 hover:bg-sidebar-border hover:text-sidebar-foreground'
            }`}
          >
            <Icon className="h-4 w-4" /> {key}
          </button>
        ))}
      </nav>
      <div className="shrink-0 space-y-1 border-t border-sidebar-border p-3">
        <button
          onClick={toggleMode}
          className="flex w-full items-center gap-3 rounded-md px-3 py-2 text-sm text-sidebar-muted transition-colors hover:bg-sidebar-border hover:text-sidebar-foreground"
        >
          {state.appTheme.mode === 'dark' ? <Sun className="h-4 w-4" /> : <Moon className="h-4 w-4" />}
          {state.appTheme.mode === 'dark' ? 'Light mode' : 'Dark mode'}
        </button>
        <button
          onClick={onLogout}
          className="flex w-full items-center gap-3 rounded-md px-3 py-2.5 text-sm font-medium text-sidebar-muted transition-colors hover:bg-sidebar-border hover:text-sidebar-foreground"
        >
          <LogOut className="h-4 w-4" /> Sign out
        </button>
      </div>
    </div>
  );

  return (
    <div className="flex min-h-screen bg-background text-foreground transition-colors">
      <aside className="hidden lg:sticky lg:top-0 lg:block lg:h-screen lg:shrink-0">{sidebar}</aside>
      {open && (
        <div className="fixed inset-0 z-40 lg:hidden">
          <div className="absolute inset-0 bg-slate-950/50" onClick={() => setOpen(false)} />
          <div className="absolute inset-y-0 left-0">{sidebar}</div>
        </div>
      )}
      <div className="min-w-0 flex-1">
        <header className="flex items-center justify-between gap-3 border-b border-border bg-card px-4 py-3 lg:hidden">
          <div className="flex items-center gap-3">
            <button onClick={() => setOpen(!open)} className="rounded-md p-2 text-muted-foreground hover:bg-accent hover:text-accent-foreground">
              {open ? <X className="h-5 w-5" /> : <Menu className="h-5 w-5" />}
            </button>
            <span className="font-semibold text-foreground">MoveRelaxed</span>
          </div>
          <button onClick={toggleMode} className="rounded-md p-2 text-muted-foreground hover:bg-accent" aria-label="Toggle color mode">
            {state.appTheme.mode === 'dark' ? <Sun className="h-4 w-4" /> : <Moon className="h-4 w-4" />}
          </button>
        </header>
        <main className="mx-auto max-w-6xl p-4 sm:p-8">{children}</main>
      </div>
    </div>
  );
}
