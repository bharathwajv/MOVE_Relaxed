import { useState } from 'react';
import type { ReactNode } from 'react';
import {
  Truck,
  LayoutDashboard,
  Users,
  FileText,
  CalendarClock,
  PackageCheck,
  Settings,
  LogOut,
  Menu,
  X,
  Sun,
  Moon,
  Search,
  PanelLeft,
} from 'lucide-react';
import { useStore } from '../store';

const nav: { key: string; label: string; icon: typeof LayoutDashboard; disabled?: boolean }[] = [
  { key: 'Dashboard', label: 'Dashboard', icon: LayoutDashboard },
  { key: 'Clients', label: 'Clients', icon: Users },
  { key: 'Quotations', label: 'Quotations', icon: FileText },
  { key: 'Scheduler', label: 'Scheduler', icon: CalendarClock, disabled: true },
  { key: 'Jobs', label: 'Jobs', icon: PackageCheck },
  { key: 'Admin', label: 'Settings', icon: Settings },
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
  const [mobileOpen, setMobileOpen] = useState(false);
  const [collapsed, setCollapsed] = useState(false);
  const [quickFilter, setQuickFilter] = useState('');

  const toggleMode = () =>
    saveAppTheme({
      ...state.appTheme,
      mode: state.appTheme.mode === 'dark' ? 'light' : 'dark',
    });

  const filteredNav = quickFilter.trim()
    ? nav.filter((item) =>
        `${item.label} ${item.key}`.toLowerCase().includes(quickFilter.trim().toLowerCase())
      )
    : nav;

  const ownerName = state.company.ownerName || 'Owner';
  const ownerEmail = state.company.email || 'admin@moverelaxed.in';
  const initials = ownerName
    .split(' ')
    .filter(Boolean)
    .slice(0, 2)
    .map((p) => p[0]?.toUpperCase())
    .join('');

  const activeLabel = nav.find((n) => n.key === tab)?.label ?? tab;

  const renderSidebar = (isMobile = false) => {
    const narrow = !isMobile && collapsed;
    return (
      <div
        className={`flex h-full flex-col bg-sidebar text-sidebar-foreground transition-all duration-200 ${
          narrow ? 'w-[68px]' : 'w-60'
        }`}
      >
        {/* Brand Header */}
        <div className="flex h-14 shrink-0 items-center justify-between px-4">
          <button
            type="button"
            onClick={() => {
              onNavigate('Dashboard');
              setMobileOpen(false);
            }}
            className="flex min-w-0 items-center gap-2.5 text-left"
          >
            <span className="relative flex h-7 w-7 shrink-0 items-center justify-center rounded-lg bg-foreground text-background shadow-sm">
              <Truck className="h-4 w-4" />
              <span className="absolute -right-0.5 -top-0.5 h-2 w-2 rounded-full bg-primary ring-2 ring-sidebar" />
            </span>
            {!narrow && (
              <span className="truncate text-[15px] font-semibold tracking-tight text-foreground">
                MoveRelaxed
              </span>
            )}
          </button>

          {!isMobile && (
            <button
              type="button"
              onClick={() => setCollapsed((c) => !c)}
              className="rounded-md p-1.5 text-sidebar-muted transition-colors hover:bg-muted hover:text-foreground"
              aria-label={collapsed ? 'Expand sidebar' : 'Collapse sidebar'}
              title={collapsed ? 'Expand sidebar' : 'Collapse sidebar'}
            >
              <PanelLeft className="h-4 w-4" />
            </button>
          )}
        </div>

        {/* Quick Actions Search */}
        {!narrow && (
          <div className="px-3 pb-3 pt-1">
            <p className="mb-1.5 px-2 text-[10px] font-semibold uppercase tracking-wider text-sidebar-muted">
              Quick Actions
            </p>
            <div className="relative">
              <Search className="pointer-events-none absolute left-2.5 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-sidebar-muted" />
              <input
                type="text"
                value={quickFilter}
                onChange={(e) => setQuickFilter(e.target.value)}
                placeholder="Search menu..."
                className="h-8 w-full rounded-lg border border-sidebar-border bg-card pl-8 pr-8 text-xs text-foreground placeholder:text-sidebar-muted focus:border-ring focus:outline-none focus:ring-2 focus:ring-ring/20"
              />
              <span className="pointer-events-none absolute right-2 top-1/2 -translate-y-1/2 rounded border border-sidebar-border bg-muted px-1 text-[10px] font-medium text-sidebar-muted">
                ⌘
              </span>
            </div>
          </div>
        )}

        {/* Navigation Menu */}
        <nav className="flex-1 overflow-y-auto px-3 py-1">
          {!narrow && (
            <p className="mb-1.5 px-2 text-[10px] font-semibold uppercase tracking-wider text-sidebar-muted">
              Menu
            </p>
          )}
          <div className="space-y-0.5">
            {filteredNav.map(({ key, label, icon: Icon, disabled }) => {
              const active = !disabled && tab === key;
              return (
                <button
                  key={key}
                  type="button"
                  disabled={disabled}
                  onClick={() => {
                    if (disabled) return;
                    onNavigate(key);
                    setMobileOpen(false);
                  }}
                  title={narrow ? (disabled ? `${label} (Disabled)` : label) : undefined}
                  className={`flex w-full items-center gap-2.5 rounded-lg px-2.5 py-2 text-[13px] transition-all ${
                    narrow ? 'justify-center px-0' : ''
                  } ${
                    disabled
                      ? 'cursor-not-allowed border border-transparent text-sidebar-muted/50 opacity-60'
                      : active
                        ? 'border border-sidebar-border bg-sidebar-accent font-medium text-sidebar-accent-foreground shadow-sm'
                        : 'border border-transparent text-sidebar-muted hover:bg-muted/70 hover:text-foreground'
                  }`}
                >
                  <Icon className={`h-4 w-4 shrink-0 ${active ? 'text-primary' : 'text-sidebar-muted'}`} />
                  {!narrow && (
                    <span className="flex flex-1 items-center justify-between gap-2 truncate">
                      <span className="truncate">{label}</span>
                      {disabled && (
                        <span className="rounded bg-muted px-1.5 py-0.5 text-[9px] font-semibold uppercase tracking-wide text-muted-foreground">
                          Soon
                        </span>
                      )}
                    </span>
                  )}
                </button>
              );
            })}
          </div>
        </nav>

        {/* Bottom Pinned Profile & Sign Out */}
        <div className="shrink-0 border-t border-sidebar-border p-3">
          {!narrow ? (
            <div className="rounded-xl border border-sidebar-border bg-card p-2 shadow-sm">
              <div className="flex items-center gap-2.5">
                <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-muted text-xs font-semibold text-foreground">
                  {initials || 'MR'}
                </div>
                <div className="min-w-0 flex-1">
                  <p className="truncate text-xs font-semibold text-foreground">{ownerName}</p>
                  <p className="truncate text-[11px] text-sidebar-muted">{ownerEmail}</p>
                </div>
                <button
                  type="button"
                  onClick={toggleMode}
                  className="rounded-md p-1.5 text-sidebar-muted transition-colors hover:bg-muted hover:text-foreground"
                  aria-label="Toggle color mode"
                  title={state.appTheme.mode === 'dark' ? 'Switch to light mode' : 'Switch to dark mode'}
                >
                  {state.appTheme.mode === 'dark' ? (
                    <Sun className="h-3.5 w-3.5" />
                  ) : (
                    <Moon className="h-3.5 w-3.5" />
                  )}
                </button>
              </div>
              <button
                type="button"
                onClick={onLogout}
                className="mt-2 flex w-full items-center justify-center gap-1.5 rounded-lg border border-border bg-muted/50 px-2.5 py-1.5 text-xs font-medium text-muted-foreground transition-colors hover:bg-muted hover:text-foreground"
              >
                <LogOut className="h-3.5 w-3.5" /> Sign out
              </button>
            </div>
          ) : (
            <div className="flex flex-col items-center gap-2">
              <button
                type="button"
                onClick={toggleMode}
                className="rounded-lg p-2 text-sidebar-muted transition-colors hover:bg-muted hover:text-foreground"
                aria-label="Toggle color mode"
              >
                {state.appTheme.mode === 'dark' ? (
                  <Sun className="h-4 w-4" />
                ) : (
                  <Moon className="h-4 w-4" />
                )}
              </button>
              <button
                type="button"
                onClick={onLogout}
                className="rounded-lg p-2 text-sidebar-muted transition-colors hover:bg-muted hover:text-foreground"
                aria-label="Sign out"
                title="Sign out"
              >
                <LogOut className="h-4 w-4" />
              </button>
            </div>
          )}
        </div>
      </div>
    );
  };

  return (
    <div className="flex min-h-screen bg-sidebar text-foreground transition-colors">
      {/* Desktop Fixed-Height Sidebar */}
      <aside className="hidden lg:sticky lg:top-0 lg:block lg:h-screen lg:shrink-0">
        {renderSidebar(false)}
      </aside>

      {/* Mobile Drawer */}
      {mobileOpen && (
        <div className="fixed inset-0 z-40 lg:hidden">
          <div
            className="absolute inset-0 bg-slate-950/40 backdrop-blur-[1px]"
            onClick={() => setMobileOpen(false)}
          />
          <div className="absolute inset-y-0 left-0 border-r border-sidebar-border shadow-xl">
            {renderSidebar(true)}
          </div>
        </div>
      )}

      {/* Floating Inset Main Content Panel */}
      <div className="flex min-w-0 flex-1 flex-col lg:py-2 lg:pr-2">
        <div className="flex min-h-screen flex-1 flex-col bg-background lg:min-h-[calc(100vh-1rem)] lg:overflow-hidden lg:rounded-xl lg:border lg:border-border lg:shadow-sm">
          {/* Clean Top Breadcrumb Header */}
          <header className="sticky top-0 z-20 flex h-14 shrink-0 items-center justify-between gap-3 border-b border-border bg-background/95 px-4 backdrop-blur sm:px-6">
            <div className="flex min-w-0 items-center gap-2 text-sm">
              <button
                type="button"
                onClick={() => setMobileOpen(!mobileOpen)}
                className="rounded-md p-1.5 text-muted-foreground hover:bg-muted hover:text-foreground lg:hidden"
                aria-label="Open menu"
              >
                {mobileOpen ? <X className="h-5 w-5" /> : <Menu className="h-5 w-5" />}
              </button>
              <span className="hidden truncate font-medium text-muted-foreground sm:inline">
                {state.company.name}
              </span>
              <span className="hidden text-muted-foreground/50 sm:inline">/</span>
              <span className="truncate font-semibold text-foreground">{activeLabel}</span>
            </div>

            <div className="flex items-center gap-2">
              <button
                type="button"
                onClick={toggleMode}
                className="rounded-lg border border-border bg-card p-1.5 text-muted-foreground transition-colors hover:bg-muted hover:text-foreground"
                aria-label="Toggle color mode"
                title={state.appTheme.mode === 'dark' ? 'Light mode' : 'Dark mode'}
              >
                {state.appTheme.mode === 'dark' ? (
                  <Sun className="h-4 w-4" />
                ) : (
                  <Moon className="h-4 w-4" />
                )}
              </button>
              <div
                className="flex h-8 w-8 items-center justify-center rounded-full border border-border bg-muted text-xs font-semibold text-foreground"
                title={ownerName}
              >
                {initials || 'MR'}
              </div>
            </div>
          </header>

          {/* Main Content Body */}
          <main className="mx-auto w-full max-w-6xl flex-1 p-4 sm:p-6 lg:p-8">{children}</main>
        </div>
      </div>
    </div>
  );
}
