import { useEffect, useRef, useState } from 'react';
import { ChevronDown, Loader2, Search, X } from 'lucide-react';
import type { Client } from '../types';
import { useStore } from '../store';

export interface PaginatedResponse<T> {
  data: T[];
  page: number;
  pageSize: number;
  total: number;
  totalPages: number;
}

const MIN_SEARCH_CHARS = 4; // "more than 3 characters"
const DEBOUNCE_MS = 300;

/**
 * Fetches matching clients from the API when VITE_API_BASE_URL is configured;
 * falls back to filtering the in-memory store for local/demo mode.
 */
export async function searchClientsApi(
  query: string,
  fallbackClients: Client[],
  page = 1,
  pageSize = 20,
  signal?: AbortSignal
): Promise<PaginatedResponse<Client>> {
  const apiBase = import.meta.env.VITE_API_BASE_URL as string | undefined;
  if (apiBase) {
    const params = new URLSearchParams({
      search: query,
      page: String(page),
      pageSize: String(pageSize),
    });
    const res = await fetch(`${apiBase.replace(/\/$/, '')}/clients?${params.toString()}`, {
      signal,
      headers: { Accept: 'application/json' },
    });
    if (!res.ok) {
      throw new Error(`Failed to fetch clients (${res.status})`);
    }
    return (await res.json()) as PaginatedResponse<Client>;
  }

  // Demo fallback simulating async API latency.
  await new Promise<void>((resolve, reject) => {
    const timer = setTimeout(resolve, 150);
    signal?.addEventListener('abort', () => {
      clearTimeout(timer);
      reject(new DOMException('Aborted', 'AbortError'));
    });
  });

  const needle = query.trim().toLowerCase();
  const matched = fallbackClients.filter((c) => {
    const hay = `${c.name} ${c.businessName} ${c.contactPerson} ${c.phone} ${c.email} ${c.city}`.toLowerCase();
    return hay.includes(needle);
  });
  const totalPages = Math.max(1, Math.ceil(matched.length / pageSize));
  const start = (page - 1) * pageSize;
  return {
    data: matched.slice(start, start + pageSize),
    page,
    pageSize,
    total: matched.length,
    totalPages,
  };
}

function getClientLabel(c: Client): string {
  return c.type === 'B2B' ? c.businessName || c.name : c.name;
}

export function ClientSearchSelect({
  value,
  onChange,
}: {
  value: string;
  onChange: (clientId: string) => void;
}) {
  const { state } = useStore();
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState('');
  const [results, setResults] = useState<Client[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [searched, setSearched] = useState(false);
  const containerRef = useRef<HTMLDivElement>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  const selectedClient = state.clients.find((c) => c.id === value) ?? results.find((c) => c.id === value);

  useEffect(() => {
    const onClickOutside = (e: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(e.target as Node)) {
        setOpen(false);
      }
    };
    document.addEventListener('mousedown', onClickOutside);
    return () => document.removeEventListener('mousedown', onClickOutside);
  }, []);

  useEffect(() => {
    if (!open) return;
    const trimmed = query.trim();

    if (trimmed.length < MIN_SEARCH_CHARS) {
      setResults([]);
      setLoading(false);
      setError('');
      setSearched(false);
      return;
    }

    const controller = new AbortController();
    setLoading(true);
    setError('');

    const timer = setTimeout(async () => {
      try {
        const res = await searchClientsApi(trimmed, state.clients, 1, 20, controller.signal);
        setResults(res.data);
        setSearched(true);
      } catch (err) {
        if ((err as Error).name !== 'AbortError') {
          setError('Unable to fetch clients. Please try again.');
        }
      } finally {
        if (!controller.signal.aborted) {
          setLoading(false);
        }
      }
    }, DEBOUNCE_MS);

    return () => {
      clearTimeout(timer);
      controller.abort();
    };
  }, [query, open, state.clients]);

  const handleOpen = () => {
    setOpen(true);
    setTimeout(() => inputRef.current?.focus(), 0);
  };

  const trimmedLen = query.trim().length;
  const listToShow = trimmedLen >= MIN_SEARCH_CHARS ? results : state.clients.slice(0, 10);

  return (
    <div ref={containerRef} className="relative">
      <button
        type="button"
        onClick={() => (open ? setOpen(false) : handleOpen())}
        className="flex w-full items-center justify-between gap-2 rounded-lg border border-input bg-card px-3 py-2 text-left text-sm text-foreground transition hover:border-slate-400 focus:border-primary focus:outline-none focus:ring-2 focus:ring-ring/20"
      >
        <span className={selectedClient ? 'truncate text-foreground' : 'text-muted-foreground/80'}>
          {selectedClient
            ? `${getClientLabel(selectedClient)} (${selectedClient.type} · ${selectedClient.phone})`
            : 'Search and select client…'}
        </span>
        <span className="flex shrink-0 items-center gap-1">
          {value && (
            <span
              role="button"
              tabIndex={0}
              aria-label="Clear selected client"
              onClick={(e) => {
                e.stopPropagation();
                onChange('');
                setQuery('');
              }}
              onKeyDown={(e) => {
                if (e.key === 'Enter' || e.key === ' ') {
                  e.stopPropagation();
                  onChange('');
                  setQuery('');
                }
              }}
              className="rounded p-0.5 text-muted-foreground/80 hover:bg-muted hover:text-muted-foreground"
            >
              <X className="h-3.5 w-3.5" />
            </span>
          )}
          <ChevronDown className={`h-4 w-4 text-muted-foreground/80 transition-transform ${open ? 'rotate-180' : ''}`} />
        </span>
      </button>

      {open && (
        <div className="absolute z-40 mt-1.5 w-full overflow-hidden rounded-xl border border-border bg-card shadow-lg">
          <div className="relative border-b border-border p-2">
            <Search className="pointer-events-none absolute left-4 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground/80" />
            <input
              ref={inputRef}
              type="text"
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === 'Escape') setOpen(false);
              }}
              placeholder="Type more than 3 characters (name, phone, email)…"
              className="w-full rounded-lg border border-border bg-muted py-1.5 pl-8 pr-8 text-sm text-foreground placeholder-slate-400 focus:border-primary focus:bg-card focus:outline-none focus:ring-2 focus:ring-ring/20"
            />
            {loading && (
              <Loader2 className="absolute right-4 top-1/2 h-4 w-4 -translate-y-1/2 animate-spin text-primary" />
            )}
          </div>

          <div className="max-h-60 overflow-y-auto py-1">
            {trimmedLen > 0 && trimmedLen < MIN_SEARCH_CHARS && (
              <p className="px-3 py-1.5 text-xs text-amber-700 bg-amber-50/70 border-b border-amber-100">
                Type {MIN_SEARCH_CHARS - trimmedLen} more character{MIN_SEARCH_CHARS - trimmedLen === 1 ? '' : 's'} to search via API…
              </p>
            )}
            {error && <p className="px-3 py-2 text-xs text-rose-600">{error}</p>}

            {!loading && listToShow.length === 0 && (
              <p className="px-3 py-4 text-center text-xs text-muted-foreground">
                {searched ? `No clients found for "${query.trim()}".` : 'No clients available.'}
              </p>
            )}

            {listToShow.map((c) => {
              const isSelected = c.id === value;
              return (
                <button
                  key={c.id}
                  type="button"
                  onClick={() => {
                    onChange(c.id);
                    setOpen(false);
                    setQuery('');
                  }}
                  className={`flex w-full items-center justify-between gap-2 px-3 py-2 text-left text-sm transition ${
                    isSelected ? 'bg-accent text-accent-foreground' : 'text-foreground/90 hover:bg-muted'
                  }`}
                >
                  <div className="min-w-0">
                    <p className="truncate font-medium">{getClientLabel(c)}</p>
                    <p className="truncate text-xs text-muted-foreground">
                      {[c.phone, c.email, c.city].filter(Boolean).join(' · ')}
                    </p>
                  </div>
                  <span className="shrink-0 rounded-full bg-muted px-2 py-0.5 text-[10px] font-medium text-muted-foreground">
                    {c.type}
                  </span>
                </button>
              );
            })}
          </div>
          <div className="border-t border-border bg-muted px-3 py-1.5 text-[11px] text-muted-foreground">
            {trimmedLen >= MIN_SEARCH_CHARS
              ? `API search active (debounced ${DEBOUNCE_MS}ms)`
              : `Showing recent clients · API search triggers after 3 characters`}
          </div>
        </div>
      )}
    </div>
  );
}
