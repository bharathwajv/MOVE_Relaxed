import { useEffect, useMemo, useState } from 'react';
import type { Client, ClientType, Quotation } from '../types';
import { useStore } from '../store';
import { Badge, Button, EmptyState, Field, Modal, Pagination, Select, TextInput, Toggle } from './ui';
import { Download, Eye, FilePlus2, Loader2, Plus, Search } from 'lucide-react';
import { QuotationPdfModal, useQuotationPdfDownloader } from './pdf/QuotationPdfModal';

const blank = (): Client => ({
  id: '',
  type: 'B2C',
  name: '',
  businessName: '',
  contactPerson: '',
  phone: '',
  email: '',
  address: '',
  city: '',
  gstNumber: '',
  panNumber: '',
  source: 'Other',
  status: 'Active',
  createdAt: '',
});

export default function Clients() {
  const { state, upsertClient } = useStore();
  const [tab, setTab] = useState<'All' | ClientType>('All');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [editing, setEditing] = useState<Client | null>(null);
  const [viewing, setViewing] = useState<Client | null>(null);
  const [errors, setErrors] = useState<Record<string, string>>({});

  const filtered = useMemo(() => {
    const q = search.trim().toLowerCase();
    return state.clients.filter((c) => {
      if (tab !== 'All' && c.type !== tab) return false;
      if (!q) return true;
      const hay = `${c.name} ${c.businessName} ${c.phone} ${c.email}`.toLowerCase();
      return hay.includes(q);
    });
  }, [state.clients, tab, search]);

  useEffect(() => {
    setPage(1);
  }, [tab, search]);

  const totalPages = Math.max(1, Math.ceil(filtered.length / pageSize));
  const safePage = Math.min(page, totalPages);
  const paginatedClients = useMemo(
    () => filtered.slice((safePage - 1) * pageSize, safePage * pageSize),
    [filtered, safePage, pageSize]
  );

  const save = () => {
    if (!editing) return;
    const errs: Record<string, string> = {};
    if (!editing.phone.trim()) errs.phone = 'Phone is required';
    if (editing.email.trim() && !/^\S+@\S+\.\S+$/.test(editing.email.trim()))
      errs.email = 'Enter a valid email';
    if (editing.type === 'B2C' && !editing.name.trim()) errs.name = 'Client name is required for B2C';
    if (editing.type === 'B2B' && !editing.businessName.trim())
      errs.businessName = 'Business name is required for B2B';
    if (
      editing.type === 'B2B' &&
      editing.gstNumber.trim() &&
      !/^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[0-9A-Z]{3}$/.test(editing.gstNumber.trim().toUpperCase())
    )
      errs.gstNumber = 'GST format looks wrong (15 chars, e.g. 33AABCU9603R1ZM)';
    if (
      editing.type === 'B2B' &&
      editing.panNumber.trim() &&
      !/^[A-Z]{5}[0-9]{4}[A-Z]{1}$/.test(editing.panNumber.trim().toUpperCase())
    )
      errs.panNumber = 'PAN format looks wrong (10 chars, e.g. AABCU9603R)';
    const dupe = state.clients.some(
      (c) => c.phone.replace(/\s/g, '') === editing.phone.replace(/\s/g, '') && c.id !== editing.id
    );
    if (dupe) errs.phone = 'A client with this phone already exists';
    setErrors(errs);
    if (Object.keys(errs).length) return;
    upsertClient({
      ...editing,
      gstNumber: editing.gstNumber.toUpperCase(),
      panNumber: editing.panNumber.toUpperCase(),
      id: editing.id || `cli-${Date.now()}`,
    });
    setEditing(null);
  };

  return (
    <div>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold text-foreground">Clients</h1>
          <p className="text-sm text-muted-foreground">{state.clients.length} total</p>
        </div>
        <Button onClick={() => { setEditing(blank()); setErrors({}); }}>
          <Plus className="h-4 w-4" /> Add client
        </Button>
      </div>

      <div className="mt-4 flex flex-wrap items-center gap-3">
        <div className="flex rounded-lg border border-input bg-card p-0.5">
          {(['All', 'B2C', 'B2B'] as const).map((t) => (
            <button
              key={t}
              onClick={() => setTab(t)}
              className={`rounded-md px-3 py-1.5 text-sm font-medium transition ${
                tab === t ? 'bg-primary text-white' : 'text-muted-foreground hover:bg-muted'
              }`}
            >
              {t}
            </button>
          ))}
        </div>
        <div className="relative w-full sm:w-64">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground/80" />
          <TextInput
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Search name, phone, email"
            className="!pl-9 w-full"
          />
        </div>
      </div>

      <div className="mt-4 overflow-hidden rounded-xl border border-border bg-card">
        {filtered.length === 0 ? (
          <div className="p-6">
            <EmptyState title="No clients found" hint="Try a different search or add a new client." />
          </div>
        ) : (
          <>
          <div className="overflow-x-auto">
          <table className="w-full min-w-[680px] text-left text-sm">
            <thead className="bg-muted text-xs uppercase tracking-wide text-muted-foreground">
              <tr>
                <th className="px-5 py-3 font-medium">Name</th>
                <th className="px-5 py-3 font-medium">Type</th>
                <th className="px-5 py-3 font-medium">Phone</th>
                <th className="px-5 py-3 font-medium">City</th>
                <th className="px-5 py-3 font-medium">Quotation</th>
                <th className="px-5 py-3" />
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {paginatedClients.map((c) => (
                <tr key={c.id} className="hover:bg-muted transition-colors">
                  <td className="px-5 py-3">
                    <button onClick={() => setViewing(c)} className="font-medium text-primary hover:underline">
                      {c.type === 'B2B' ? c.businessName : c.name}
                    </button>
                    <div className="text-xs text-muted-foreground">{c.email}</div>
                  </td>
                  <td className="px-5 py-3"><Badge color={c.type === 'B2B' ? 'blue' : 'slate'}>{c.type}</Badge></td>
                  <td className="px-5 py-3 text-muted-foreground">{c.phone}</td>
                  <td className="px-5 py-3 text-muted-foreground">{c.city || '—'}</td>
                  <td className="px-5 py-3">
                    <Button
                      variant="secondary"
                      className="!px-3 !py-1.5 text-xs"
                      onClick={() => window.dispatchEvent(new CustomEvent('goto-quotation', { detail: c.id }))}
                    >
                      <FilePlus2 className="h-3.5 w-3.5 text-primary" /> Generate quote
                    </Button>
                  </td>
                  <td className="px-5 py-3 text-right">
                    <Button variant="ghost" onClick={() => { setEditing({ ...c }); setErrors({}); }}>
                      Edit
                    </Button>
                  </td>
                </tr>
              ))}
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

      <Modal
        open={!!editing}
        title={editing?.id ? 'Edit client' : 'Add client'}
        onClose={() => setEditing(null)}
        wide
      >
        {editing && (
          <div className="space-y-4">
            <div className="flex gap-2">
              {(['B2C', 'B2B'] as const).map((t) => (
                <button
                  key={t}
                  onClick={() => setEditing({ ...editing, type: t })}
                  className={`flex-1 rounded-lg border px-4 py-2.5 text-sm font-medium transition ${
                    editing.type === t
                      ? 'border-primary bg-accent text-primary'
                      : 'border-input text-muted-foreground hover:bg-muted'
                  }`}
                >
                  {t === 'B2C' ? 'B2C — Individual' : 'B2B — Business'}
                </button>
              ))}
            </div>
            <div className="grid gap-4 sm:grid-cols-2">
              {editing.type === 'B2C' ? (
                <Field label="Client name" required error={errors.name}>
                  <TextInput value={editing.name} onChange={(e) => setEditing({ ...editing, name: e.target.value })} />
                </Field>
              ) : (
                <>
                  <Field label="Business name" required error={errors.businessName}>
                    <TextInput
                      value={editing.businessName}
                      onChange={(e) => setEditing({ ...editing, businessName: e.target.value })}
                    />
                  </Field>
                  <Field label="Contact person">
                    <TextInput
                      value={editing.contactPerson}
                      onChange={(e) => setEditing({ ...editing, contactPerson: e.target.value })}
                    />
                  </Field>
                </>
              )}
              <Field label="Phone" required error={errors.phone}>
                <TextInput value={editing.phone} onChange={(e) => setEditing({ ...editing, phone: e.target.value })} />
              </Field>
              <Field label="Email" error={errors.email}>
                <TextInput value={editing.email} onChange={(e) => setEditing({ ...editing, email: e.target.value })} />
              </Field>
              {editing.type === 'B2B' && (
                <>
                  <Field label="GST number" error={errors.gstNumber}>
                    <TextInput
                      value={editing.gstNumber}
                      onChange={(e) => setEditing({ ...editing, gstNumber: e.target.value.toUpperCase() })}
                      placeholder="33AABCU9603R1ZM"
                    />
                  </Field>
                  <Field label="PAN" error={errors.panNumber}>
                    <TextInput
                      value={editing.panNumber}
                      onChange={(e) => setEditing({ ...editing, panNumber: e.target.value.toUpperCase() })}
                      placeholder="AABCU9603R"
                    />
                  </Field>
                </>
              )}
              <Field label="Source">
                <Select value={editing.source} onChange={(e) => setEditing({ ...editing, source: e.target.value })}>
                  {state.particulars && ['Google', 'Reference', 'Walk-in', 'IndiaMART', 'JustDial', 'Other'].map((s) => (
                    <option key={s}>{s}</option>
                  ))}
                </Select>
              </Field>
              <Field label="City">
                <TextInput value={editing.city} onChange={(e) => setEditing({ ...editing, city: e.target.value })} />
              </Field>
            </div>
            <Toggle
              checked={editing.status === 'Active'}
              onChange={(v) => setEditing({ ...editing, status: v ? 'Active' : 'Inactive' })}
              label={editing.status === 'Active' ? 'Active' : 'Inactive'}
            />
            <div className="flex justify-end gap-2 border-t border-border pt-4">
              <Button variant="secondary" onClick={() => setEditing(null)}>Cancel</Button>
              <Button onClick={save}>Save client</Button>
            </div>
          </div>
        )}
      </Modal>

      <Modal open={!!viewing} title="Client details" onClose={() => setViewing(null)} wide>
        {viewing && <ClientDetail client={viewing} />}
      </Modal>
    </div>
  );
}

function ClientDetail({ client }: { client: Client }) {
  const { state, confirmQuotation } = useStore();
  const { download: downloadPdf, downloadingId } = useQuotationPdfDownloader();
  const quotes = state.quotations.filter((q) => q.clientId === client.id);
  const jobs = state.jobs.filter((j) => j.clientId === client.id);
  const comms = state.communications.filter((c) => c.clientId === client.id);
  const [tab, setTab] = useState<'Quotations' | 'Jobs' | 'Communication'>('Quotations');
  const [viewingQuote, setViewingQuote] = useState<Quotation | null>(null);

  return (
    <div>
      <div className="flex flex-wrap items-center gap-3">
        <h3 className="text-lg font-semibold text-foreground">
          {client.type === 'B2B' ? client.businessName : client.name}
        </h3>
        <Badge color={client.type === 'B2B' ? 'blue' : 'slate'}>{client.type}</Badge>
        <Badge color={client.status === 'Active' ? 'green' : 'red'}>{client.status}</Badge>
        <Button
          className="ml-auto"
          onClick={() => {
            window.dispatchEvent(new CustomEvent('goto-quotation', { detail: client.id }));
            const evt = new CustomEvent('close-modal');
            window.dispatchEvent(evt);
          }}
        >
          Create quotation
        </Button>
      </div>
      <div className="mt-2 grid gap-1 text-sm text-muted-foreground sm:grid-cols-2">
        <span>{client.phone}</span>
        <span>{client.email}</span>
        {client.address && <span className="sm:col-span-2">{client.address}, {client.city}</span>}
        {client.type === 'B2B' && (
          <>
            <span>GST: {client.gstNumber}</span>
            <span>PAN: {client.panNumber}</span>
          </>
        )}
      </div>
      <div className="mt-4 flex gap-1 border-b border-border">
        {(['Quotations', 'Jobs', 'Communication'] as const).map((t) => (
          <button
            key={t}
            onClick={() => setTab(t)}
            className={`-mb-px border-b-2 px-3 py-2 text-sm font-medium transition ${
              tab === t ? 'border-primary text-primary' : 'border-transparent text-muted-foreground hover:text-foreground/90'
            }`}
          >
            {t} ({t === 'Quotations' ? quotes.length : t === 'Jobs' ? jobs.length : comms.length})
          </button>
        ))}
      </div>
      <div className="mt-3 min-h-32 space-y-2">
        {tab === 'Quotations' &&
          (quotes.length ? (
            quotes.map((q) => (
              <div key={q.id} className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-border px-4 py-2.5 text-sm">
                <div className="flex items-center gap-2">
                  <span className="font-medium text-foreground">{q.number}</span>
                  <Badge color={q.status === 'Confirmed' ? 'green' : 'amber'}>{q.status}</Badge>
                </div>
                <div className="flex items-center gap-1">
                  <Button variant="ghost" className="!px-2.5 !py-1 text-xs" onClick={() => setViewingQuote(q)}>
                    <Eye className="h-3.5 w-3.5" /> View PDF
                  </Button>
                  <Button
                    variant="ghost"
                    className="!px-2 !py-1 text-xs"
                    disabled={downloadingId === q.id}
                    onClick={() => downloadPdf(q)}
                    aria-label={`Download PDF for ${q.number}`}
                  >
                    {downloadingId === q.id ? (
                      <Loader2 className="h-3.5 w-3.5 animate-spin" />
                    ) : (
                      <Download className="h-3.5 w-3.5" />
                    )}
                  </Button>
                </div>
              </div>
            ))
          ) : (
            <p className="text-sm text-muted-foreground">No quotations yet.</p>
          ))}
        {tab === 'Jobs' &&
          (jobs.length ? (
            jobs.map((j) => (
              <div key={j.id} className="flex items-center justify-between rounded-lg border border-border px-4 py-2.5 text-sm">
                <span className="font-medium text-foreground">{j.number}</span>
                <span className="text-muted-foreground">{j.status}</span>
              </div>
            ))
          ) : (
            <p className="text-sm text-muted-foreground">No jobs yet.</p>
          ))}
        {tab === 'Communication' &&
          (comms.length ? (
            comms.map((c) => (
              <div key={c.id} className="rounded-lg border border-border px-4 py-2.5 text-sm">
                <div className="flex items-center justify-between">
                  <span className="font-medium text-foreground">{c.channel} — {c.documentType}</span>
                  <span className="text-xs text-muted-foreground/80">{new Date(c.sentOn).toLocaleString('en-IN')}</span>
                </div>
                <p className="text-muted-foreground">{c.message}</p>
              </div>
            ))
          ) : (
            <p className="text-sm text-muted-foreground">No communication history yet.</p>
          ))}
      </div>
      <QuotationPdfModal
        quotation={viewingQuote}
        onClose={() => setViewingQuote(null)}
        onConfirm={(q) => {
          confirmQuotation(q.id);
          setViewingQuote(null);
        }}
      />
    </div>
  );
}
