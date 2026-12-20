import { useState } from 'react';
import type { AppThemeSettings, BankDetails, CompanyDetails, InventoryItem, Particular, PdfSettings, TermsSet, VehicleType } from '../types';
import { useStore } from '../store';
import { Badge, Button, Field, Modal, Select, TextArea, TextInput, Toggle } from './ui';
import { Check, Eye, Moon, Plus, RotateCcw, Sun, Trash2 } from 'lucide-react';
import { uid, formatINR } from '../lib';
import { PDF_THEME_OPTIONS } from '@/lib/pdf-engine';
import { APP_RADIUS_OPTIONS, APP_THEME_PRESETS, DEFAULT_APP_THEME } from '@/lib/app-theme';
import { QuotationPdfModal } from './pdf/QuotationPdfModal';
import { Tabs, TabsList, TabsTrigger } from './ui/tabs';

const tabs = ['Company', 'Bank', 'Theme', 'PDF Template', 'Vehicles', 'Items', 'Charges', 'Terms', 'Employees'] as const;
type Tab = (typeof tabs)[number];

export default function Admin() {
  const [tab, setTab] = useState<Tab>('Company');

  return (
    <div>
      <h1 className="text-xl font-semibold text-foreground">Admin configuration</h1>
      <p className="text-sm text-muted-foreground">Everything shown on your app theme, PDFs, and forms is configured here.</p>
      <div className="mt-4 overflow-x-auto">
        <Tabs value={tab} onValueChange={(v) => setTab(v as Tab)}>
          <TabsList className="h-auto flex-wrap justify-start">
            {tabs.map((t) => (
              <TabsTrigger key={t} value={t}>
                {t}
              </TabsTrigger>
            ))}
          </TabsList>
        </Tabs>
      </div>
      <div className="mt-5">
        {tab === 'Company' && <CompanyTab />}
        {tab === 'Bank' && <BankTab />}
        {tab === 'Theme' && <ThemeTab />}
        {tab === 'PDF Template' && <PdfTemplateTab />}
        {tab === 'Vehicles' && <VehiclesTab />}
        {tab === 'Items' && <ItemsTab />}
        {tab === 'Charges' && <ChargesTab />}
        {tab === 'Terms' && <TermsTab />}
        {tab === 'Employees' && <EmployeesTab />}
      </div>
    </div>
  );
}

function CompanyTab() {
  const { state, saveCompany } = useStore();
  const [form, setForm] = useState<CompanyDetails>(state.company);
  const [saved, setSaved] = useState(false);
  const set = (k: keyof CompanyDetails) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setForm((f) => ({ ...f, [k]: e.target.value }));

  const handleLogoUpload = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => {
      if (typeof reader.result === 'string') {
        setForm((f) => ({ ...f, logoUrl: reader.result as string }));
      }
    };
    reader.readAsDataURL(file);
  };

  return (
    <div className="max-w-3xl space-y-4 rounded-xl border border-border bg-card p-6">
      <div className="flex flex-wrap items-center gap-4 rounded-lg border border-border bg-muted/50 p-4">
        <div className="flex h-16 w-28 shrink-0 items-center justify-center overflow-hidden rounded-lg border border-dashed border-input bg-card">
          {form.logoUrl ? (
            <img src={form.logoUrl} alt="Company logo" className="max-h-14 max-w-24 object-contain" />
          ) : (
            <span className="text-[11px] text-muted-foreground/80">No logo</span>
          )}
        </div>
        <div className="flex-1 min-w-48">
          <p className="text-sm font-medium text-foreground/90">Company logo (shown on PDFs)</p>
          <p className="text-xs text-muted-foreground">Upload a PNG, JPG, or WebP image for the quotation PDF header.</p>
          <div className="mt-2 flex flex-wrap items-center gap-2">
            <label className="cursor-pointer rounded-lg border border-input bg-card px-3 py-1.5 text-xs font-medium text-foreground/90 transition hover:bg-muted">
              {form.logoUrl ? 'Change logo' : 'Upload logo'}
              <input type="file" accept="image/png,image/jpeg,image/webp" onChange={handleLogoUpload} className="hidden" />
            </label>
            {form.logoUrl && (
              <Button variant="ghost" className="!px-2.5 !py-1.5 text-xs text-rose-600 hover:bg-rose-50" onClick={() => setForm((f) => ({ ...f, logoUrl: '' }))}>
                Remove
              </Button>
            )}
          </div>
        </div>
      </div>

      <div className="grid gap-4 sm:grid-cols-2">
        <Field label="Company name" required><TextInput value={form.name} onChange={set('name')} /></Field>
        <Field label="Owner name"><TextInput value={form.ownerName} onChange={set('ownerName')} /></Field>
        <Field label="Phone"><TextInput value={form.phone} onChange={set('phone')} /></Field>
        <Field label="Email"><TextInput value={form.email} onChange={set('email')} /></Field>
        <Field label="Address" className="sm:col-span-2"><TextInput value={form.address} onChange={set('address')} /></Field>
        <Field label="City"><TextInput value={form.city} onChange={set('city')} /></Field>
        <Field label="State"><TextInput value={form.state} onChange={set('state')} /></Field>
        <Field label="Pincode"><TextInput value={form.pincode} onChange={set('pincode')} /></Field>
        <Field label="Website"><TextInput value={form.website} onChange={set('website')} /></Field>
        <Field label="GSTIN"><TextInput value={form.gstin} onChange={set('gstin')} /></Field>
        <Field label="PAN"><TextInput value={form.pan} onChange={set('pan')} /></Field>
        <Field label="Tagline / certifications" className="sm:col-span-2"><TextInput value={form.tagline} onChange={set('tagline')} /></Field>
      </div>
      <div className="flex items-center gap-3">
        <Button onClick={() => { saveCompany(form); setSaved(true); setTimeout(() => setSaved(false), 2000); }}>
          Save company details
        </Button>
        {saved && <span className="text-xs font-medium text-emerald-700">Saved!</span>}
      </div>
    </div>
  );
}

function BankTab() {
  const { state, saveBank } = useStore();
  const [form, setForm] = useState<BankDetails>(state.bank);
  const set = (k: keyof BankDetails) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setForm((f) => ({ ...f, [k]: e.target.value }));
  return (
    <div className="max-w-3xl space-y-4 rounded-xl border border-border bg-card p-6">
      <div className="grid gap-4 sm:grid-cols-2">
        <Field label="Account name"><TextInput value={form.accountName} onChange={set('accountName')} /></Field>
        <Field label="Bank"><TextInput value={form.bank} onChange={set('bank')} /></Field>
        <Field label="Branch"><TextInput value={form.branch} onChange={set('branch')} /></Field>
        <Field label="Account number"><TextInput value={form.accountNumber} onChange={set('accountNumber')} /></Field>
        <Field label="Account type">
          <Select value={form.accountType} onChange={(e) => setForm((f) => ({ ...f, accountType: e.target.value }))}>
            {['Current Account', 'Savings Account'].map((t) => <option key={t}>{t}</option>)}
          </Select>
        </Field>
        <Field label="IFSC"><TextInput value={form.ifsc} onChange={set('ifsc')} /></Field>
        <Field label="GPay / UPI ID"><TextInput value={form.upi} onChange={set('upi')} /></Field>
      </div>
      <Button onClick={() => saveBank(form)}>Save bank details</Button>
    </div>
  );
}

function ThemeTab() {
  const { state, saveAppTheme } = useStore();
  const [saved, setSaved] = useState(false);
  const current = state.appTheme;

  const update = (patch: Partial<AppThemeSettings>) => {
    saveAppTheme({ ...current, ...patch });
    setSaved(true);
    setTimeout(() => setSaved(false), 1800);
  };

  return (
    <div className="max-w-4xl space-y-6 rounded-lg border border-border bg-card p-6 text-card-foreground shadow-sm">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h2 className="text-sm font-semibold text-foreground">App Theme & Appearance (shadcn/ui)</h2>
          <p className="mt-0.5 text-xs text-muted-foreground">
            Changes apply immediately across the entire app and are saved to your browser settings.
          </p>
        </div>
        <div className="flex items-center gap-2">
          {saved && <span className="text-xs font-medium text-emerald-600 dark:text-emerald-400">Applied!</span>}
          <Button variant="secondary" size="sm" onClick={() => update(DEFAULT_APP_THEME)}>
            <RotateCcw className="h-3.5 w-3.5" /> Reset default
          </Button>
        </div>
      </div>

      {/* Color Presets */}
      <div>
        <span className="mb-2.5 block text-sm font-medium text-foreground">Color Preset</span>
        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {APP_THEME_PRESETS.map((preset) => {
            const active = current.preset === preset.id;
            return (
              <button
                key={preset.id}
                type="button"
                onClick={() => update({ preset: preset.id })}
                className={`rounded-lg border p-3.5 text-left transition ${
                  active
                    ? 'border-primary bg-accent/60 ring-1 ring-primary'
                    : 'border-border bg-background hover:border-primary/50'
                }`}
              >
                <div className="flex items-center justify-between gap-2">
                  <div className="flex items-center gap-2">
                    <span className="flex overflow-hidden rounded-full border border-black/10">
                      <span className="h-4 w-2.5" style={{ backgroundColor: preset.sidebarSwatch }} />
                      <span className="h-4 w-2.5" style={{ backgroundColor: preset.swatch }} />
                    </span>
                    <span className="text-sm font-medium text-foreground">{preset.label}</span>
                  </div>
                  {active && <Check className="h-4 w-4 text-primary" />}
                </div>
                <p className="mt-1.5 text-xs text-muted-foreground">{preset.description}</p>
              </button>
            );
          })}
        </div>
      </div>

      {/* Mode & Border Radius */}
      <div className="grid gap-6 sm:grid-cols-2">
        <div>
          <span className="mb-2 block text-sm font-medium text-foreground">Color Mode</span>
          <div className="inline-flex rounded-lg border border-border bg-muted p-1">
            <button
              type="button"
              onClick={() => update({ mode: 'light' })}
              className={`inline-flex items-center gap-1.5 rounded-md px-3 py-1.5 text-xs font-medium transition ${
                current.mode === 'light' ? 'bg-background text-foreground shadow-sm' : 'text-muted-foreground hover:text-foreground'
              }`}
            >
              <Sun className="h-3.5 w-3.5" /> Light
            </button>
            <button
              type="button"
              onClick={() => update({ mode: 'dark' })}
              className={`inline-flex items-center gap-1.5 rounded-md px-3 py-1.5 text-xs font-medium transition ${
                current.mode === 'dark' ? 'bg-background text-foreground shadow-sm' : 'text-muted-foreground hover:text-foreground'
              }`}
            >
              <Moon className="h-3.5 w-3.5" /> Dark
            </button>
          </div>
        </div>

        <div>
          <span className="mb-2 block text-sm font-medium text-foreground">Corner Radius</span>
          <div className="inline-flex flex-wrap gap-1.5 rounded-lg border border-border bg-muted p-1">
            {APP_RADIUS_OPTIONS.map((opt) => (
              <button
                key={opt.id}
                type="button"
                onClick={() => update({ radius: opt.id })}
                className={`rounded-md px-3 py-1.5 text-xs font-medium transition ${
                  current.radius === opt.id
                    ? 'bg-background text-foreground shadow-sm'
                    : 'text-muted-foreground hover:text-foreground'
                }`}
              >
                {opt.label}
              </button>
            ))}
          </div>
        </div>
      </div>

      {/* Live Preview */}
      <div className="rounded-lg border border-border bg-background p-4">
        <p className="mb-3 text-xs font-medium uppercase tracking-wide text-muted-foreground">Live Component Preview</p>
        <div className="flex flex-wrap items-center gap-3">
          <Button>Primary Action</Button>
          <Button variant="secondary">Secondary</Button>
          <Button variant="outline">Outline</Button>
          <Button variant="destructive">Delete</Button>
          <Badge color="primary">Active Theme</Badge>
          <Badge color="green">Confirmed</Badge>
          <Badge color="amber">Pending</Badge>
        </div>
        <div className="mt-4 grid gap-3 sm:grid-cols-2">
          <Field label="Sample Input">
            <TextInput placeholder="Type here to preview focus ring…" />
          </Field>
          <div className="flex items-end pb-2">
            <Toggle checked={current.mode === 'dark'} onChange={(v) => update({ mode: v ? 'dark' : 'light' })} label="Dark mode enabled" />
          </div>
        </div>
      </div>
    </div>
  );
}

function PdfTemplateTab() {
  const { state, savePdfSettings, saveCompany } = useStore();
  const [form, setForm] = useState<PdfSettings>(state.pdfSettings);
  const [saved, setSaved] = useState(false);
  const [previewOpen, setPreviewOpen] = useState(false);

  const sampleQuotation = state.quotations[0] ?? null;

  const handleSave = () => {
    savePdfSettings(form);
    setSaved(true);
    setTimeout(() => setSaved(false), 2000);
  };

  const handleLogoUpload = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => {
      if (typeof reader.result === 'string') {
        saveCompany({ ...state.company, logoUrl: reader.result as string });
      }
    };
    reader.readAsDataURL(file);
  };

  return (
    <div className="max-w-4xl space-y-6 rounded-xl border border-border bg-card p-6">
      <div>
        <h2 className="text-sm font-semibold text-foreground">Default PDF template & theme (pdfcn)</h2>
        <p className="mt-0.5 text-xs text-muted-foreground">
          Configure how quotation PDFs look when viewed or downloaded. You can still override these per preview.
        </p>
      </div>

      {/* Company Logo quick-manage directly inside PDF Template settings */}
      <div className="flex flex-wrap items-center gap-4 rounded-lg border border-border bg-muted/60 p-4">
        <div className="flex h-14 w-24 shrink-0 items-center justify-center overflow-hidden rounded-lg border border-dashed border-input bg-card">
          {state.company.logoUrl ? (
            <img src={state.company.logoUrl} alt="Company logo" className="max-h-12 max-w-20 object-contain" />
          ) : (
            <span className="text-[11px] text-muted-foreground/80">No logo</span>
          )}
        </div>
        <div className="flex-1 min-w-48">
          <p className="text-sm font-medium text-foreground">PDF Header Logo</p>
          <p className="text-xs text-muted-foreground">
            Synced with Company details. PNG, JPG, or WebP recommended.
          </p>
          <div className="mt-2 flex flex-wrap items-center gap-2">
            <label className="cursor-pointer rounded-lg border border-input bg-card px-3 py-1 text-xs font-medium text-foreground/90 transition hover:bg-muted">
              {state.company.logoUrl ? 'Change logo' : 'Upload logo'}
              <input type="file" accept="image/png,image/jpeg,image/webp" onChange={handleLogoUpload} className="hidden" />
            </label>
            {state.company.logoUrl && (
              <Button
                variant="ghost"
                className="!px-2 !py-1 text-xs text-rose-600 hover:bg-rose-50"
                onClick={() => saveCompany({ ...state.company, logoUrl: '' })}
              >
                Remove
              </Button>
            )}
          </div>
        </div>
      </div>

      <div>
        <span className="mb-2 block text-sm font-medium text-foreground/90">Theme preset</span>
        <div className="grid gap-2.5 sm:grid-cols-3">
          {PDF_THEME_OPTIONS.map((opt) => {
            const selected = form.theme === opt.id;
            return (
              <button
                key={opt.id}
                type="button"
                onClick={() => setForm((f) => ({ ...f, theme: opt.id }))}
                className={`rounded-lg border p-3 text-left transition ${
                  selected
                    ? 'border-primary bg-accent/60 ring-1 ring-ring/30'
                    : 'border-border bg-card hover:border-input'
                }`}
              >
                <div className="flex items-center justify-between">
                  <span className="flex items-center gap-2 text-sm font-medium text-foreground">
                    <span className="h-3 w-3 rounded-full border border-black/10" style={{ backgroundColor: opt.swatch }} />
                    {opt.label}
                  </span>
                  {selected && <Check className="h-4 w-4 text-primary" />}
                </div>
                <p className="mt-1 text-xs text-muted-foreground">{opt.description}</p>
              </button>
            );
          })}
        </div>
      </div>

      <div className="grid gap-4 sm:grid-cols-2">
        <Field label="Default layout template">
          <Select
            value={form.template}
            onChange={(e) => {
              const template = e.target.value as PdfSettings['template'];
              setForm((f) => ({ ...f, template, showCftTable: template === 'detailed' }));
            }}
          >
            <option value="detailed">Detailed (with Page 2 CFT inventory)</option>
            <option value="letter">Letter style (compact single-page)</option>
          </Select>
        </Field>
        <Field label="Watermark text (when enabled)">
          <TextInput
            value={form.watermarkText}
            onChange={(e) => setForm((f) => ({ ...f, watermarkText: e.target.value }))}
            placeholder="e.g. TRIAL or DRAFT"
          />
        </Field>
      </div>

      <div>
        <span className="mb-2 block text-sm font-medium text-foreground/90">Visible sections</span>
        <div className="grid gap-3 sm:grid-cols-2 md:grid-cols-3">
          <Toggle
            checked={form.showBreakup}
            onChange={(v) => setForm((f) => ({ ...f, showBreakup: v }))}
            label="Show itemised breakup"
          />
          <Toggle
            checked={form.showCftTable}
            onChange={(v) => setForm((f) => ({ ...f, showCftTable: v }))}
            label="Include CFT inventory page"
          />
          <Toggle
            checked={form.showBankDetails}
            onChange={(v) => setForm((f) => ({ ...f, showBankDetails: v }))}
            label="Show bank details"
          />
          <Toggle
            checked={form.showUpiQr}
            onChange={(v) => setForm((f) => ({ ...f, showUpiQr: v }))}
            label="Show UPI QR code"
          />
          <Toggle
            checked={form.showWatermark}
            onChange={(v) => setForm((f) => ({ ...f, showWatermark: v }))}
            label="Show diagonal watermark"
          />
        </div>
      </div>

      <div className="grid gap-4 sm:grid-cols-2">
        <Field label="Intro paragraph" className="sm:col-span-2">
          <TextArea
            rows={3}
            value={form.introText}
            onChange={(e) => setForm((f) => ({ ...f, introText: e.target.value }))}
          />
        </Field>
        <Field label="Footer text" className="sm:col-span-2">
          <TextInput
            value={form.footerText}
            onChange={(e) => setForm((f) => ({ ...f, footerText: e.target.value }))}
          />
        </Field>
        <Field label="Signatory name">
          <TextInput
            value={form.signatoryName}
            onChange={(e) => setForm((f) => ({ ...f, signatoryName: e.target.value }))}
          />
        </Field>
        <Field label="Signatory title">
          <TextInput
            value={form.signatoryTitle}
            onChange={(e) => setForm((f) => ({ ...f, signatoryTitle: e.target.value }))}
          />
        </Field>
      </div>

      <div className="flex flex-wrap items-center gap-3 border-t border-border pt-4">
        <Button onClick={handleSave}>Save PDF settings</Button>
        {sampleQuotation && (
          <Button
            variant="secondary"
            onClick={() => {
              savePdfSettings(form);
              setPreviewOpen(true);
            }}
          >
            <Eye className="h-4 w-4" /> Save & preview sample
          </Button>
        )}
        {saved && <span className="text-xs font-medium text-emerald-700">Saved!</span>}
      </div>

      {previewOpen && sampleQuotation && (
        <QuotationPdfModal quotation={sampleQuotation} onClose={() => setPreviewOpen(false)} />
      )}
    </div>
  );
}

function VehiclesTab() {
  const { state, upsertVehicle, removeVehicle } = useStore();
  const [editing, setEditing] = useState<VehicleType | null>(null);
  return (
    <div className="max-w-3xl rounded-xl border border-border bg-card p-6">
      <div className="flex items-center justify-between">
        <h2 className="text-sm font-semibold text-foreground">Vehicle types</h2>
        <Button onClick={() => setEditing({ id: '', name: '', capacityCft: 0, active: true })}>
          <Plus className="h-4 w-4" /> Add vehicle
        </Button>
      </div>
      <div className="mt-4 overflow-x-auto">
        <table className="w-full min-w-[460px] text-left text-sm">
          <thead className="text-xs uppercase text-muted-foreground/80">
            <tr><th className="py-2">Name</th><th className="py-2">Capacity (CFT)</th><th className="py-2">Active</th><th /></tr>
          </thead>
          <tbody className="divide-y divide-border">
            {state.vehicles.map((v) => (
              <tr key={v.id}>
                <td className="py-2.5 font-medium text-foreground/90">{v.name}</td>
                <td className="py-2.5 text-muted-foreground">{v.capacityCft}</td>
                <td className="py-2.5">{v.active ? 'Yes' : 'No'}</td>
                <td className="py-2.5 text-right whitespace-nowrap">
                  <Button variant="ghost" onClick={() => setEditing(v)}>Edit</Button>
                  <Button variant="ghost" onClick={() => removeVehicle(v.id)}><Trash2 className="h-4 w-4" /></Button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Modal open={!!editing} title="Vehicle type" onClose={() => setEditing(null)}>
        {editing && (
          <div className="space-y-4">
            <Field label="Name" required><TextInput value={editing.name} onChange={(e) => setEditing({ ...editing, name: e.target.value })} /></Field>
            <Field label="Capacity (CFT)" required>
              <TextInput type="number" value={editing.capacityCft || ''} onChange={(e) => setEditing({ ...editing, capacityCft: +e.target.value })} />
            </Field>
            <Toggle checked={editing.active} onChange={(v) => setEditing({ ...editing, active: v })} label="Active" />
            <div className="flex justify-end gap-2">
              <Button variant="secondary" onClick={() => setEditing(null)}>Cancel</Button>
              <Button onClick={() => { upsertVehicle({ ...editing, id: editing.id || `veh-${uid()}` }); setEditing(null); }}>Save</Button>
            </div>
          </div>
        )}
      </Modal>
    </div>
  );
}

function ItemsTab() {
  const { state, upsertItem, removeItem, upsertCategory } = useStore();
  const [editing, setEditing] = useState<InventoryItem | null>(null);
  const [newCat, setNewCat] = useState('');
  return (
    <div className="max-w-4xl rounded-xl border border-border bg-card p-6">
      <div className="flex items-center justify-between">
        <h2 className="text-sm font-semibold text-foreground">Inventory items</h2>
        <Button onClick={() => setEditing({ id: '', categoryId: state.categories[0]?.id ?? '', name: '', cft: 0, active: true })}>
          <Plus className="h-4 w-4" /> Add item
        </Button>
      </div>
      <div className="mt-4 flex flex-wrap gap-2">
        <TextInput value={newCat} onChange={(e) => setNewCat(e.target.value)} placeholder="New category name" className="w-full sm:w-56" />
        <Button variant="secondary" onClick={() => { if (newCat.trim()) { upsertCategory({ id: `cat-${uid()}`, name: newCat.trim() }); setNewCat(''); } }}>
          Add category
        </Button>
      </div>
      <div className="mt-4 overflow-x-auto">
        <table className="w-full min-w-[500px] text-left text-sm">
          <thead className="text-xs uppercase text-muted-foreground/80">
            <tr><th className="py-2">Item</th><th className="py-2">Category</th><th className="py-2">CFT</th><th className="py-2">Active</th><th /></tr>
          </thead>
          <tbody className="divide-y divide-border">
            {state.items.map((i) => (
              <tr key={i.id}>
                <td className="py-2.5 font-medium text-foreground/90">{i.name}</td>
                <td className="py-2.5 text-muted-foreground">{state.categories.find((c) => c.id === i.categoryId)?.name ?? '—'}</td>
                <td className="py-2.5 text-muted-foreground">{i.cft}</td>
                <td className="py-2.5">{i.active ? 'Yes' : 'No'}</td>
                <td className="py-2.5 text-right whitespace-nowrap">
                  <Button variant="ghost" onClick={() => setEditing(i)}>Edit</Button>
                  <Button variant="ghost" onClick={() => removeItem(i.id)}><Trash2 className="h-4 w-4" /></Button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Modal open={!!editing} title="Item" onClose={() => setEditing(null)}>
        {editing && (
          <div className="space-y-4">
            <Field label="Name" required><TextInput value={editing.name} onChange={(e) => setEditing({ ...editing, name: e.target.value })} /></Field>
            <Field label="Category">
              <Select value={editing.categoryId} onChange={(e) => setEditing({ ...editing, categoryId: e.target.value })}>
                {state.categories.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
              </Select>
            </Field>
            <Field label="CFT value" required>
              <TextInput type="number" value={editing.cft || ''} onChange={(e) => setEditing({ ...editing, cft: +e.target.value })} />
            </Field>
            <Toggle checked={editing.active} onChange={(v) => setEditing({ ...editing, active: v })} label="Active" />
            <div className="flex justify-end gap-2">
              <Button variant="secondary" onClick={() => setEditing(null)}>Cancel</Button>
              <Button onClick={() => { upsertItem({ ...editing, id: editing.id || `itm-${uid()}` }); setEditing(null); }}>Save</Button>
            </div>
          </div>
        )}
      </Modal>
    </div>
  );
}

function ChargesTab() {
  const { state, upsertParticular, removeParticular, saveDiscountPresets } = useStore();
  const [editing, setEditing] = useState<Particular | null>(null);
  const [newPreset, setNewPreset] = useState('');

  const addPreset = () => {
    const val = Number(newPreset);
    if (!Number.isFinite(val) || val <= 0 || val > 100) return;
    if (state.discountPresets.includes(val)) {
      setNewPreset('');
      return;
    }
    const next = [...state.discountPresets, val].sort((a, b) => a - b);
    saveDiscountPresets(next);
    setNewPreset('');
  };

  const removePreset = (pct: number) => {
    saveDiscountPresets(state.discountPresets.filter((p) => p !== pct));
  };

  return (
    <div className="max-w-3xl space-y-6">
      <div className="rounded-xl border border-border bg-card p-6">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div>
            <h2 className="text-sm font-semibold text-foreground">Discount presets (%)</h2>
            <p className="text-xs text-muted-foreground">
              Quick-select percentage presets shown under Discount in the Quotation pricing tab.
            </p>
          </div>
        </div>
        <div className="mt-4 flex flex-wrap items-center gap-2">
          {state.discountPresets.length === 0 ? (
            <span className="text-xs text-muted-foreground">No presets configured yet.</span>
          ) : (
            state.discountPresets.map((pct) => (
              <span
                key={pct}
                className="inline-flex items-center gap-1.5 rounded-full border border-border bg-muted px-3 py-1 text-xs font-medium text-foreground"
              >
                {pct}%
                <button
                  type="button"
                  onClick={() => removePreset(pct)}
                  className="text-muted-foreground transition-colors hover:text-destructive"
                  aria-label={`Remove ${pct}% preset`}
                >
                  ×
                </button>
              </span>
            ))
          )}
        </div>
        <div className="mt-4 flex flex-wrap items-center gap-2">
          <TextInput
            type="number"
            min={1}
            max={100}
            step="0.5"
            value={newPreset}
            onChange={(e) => setNewPreset(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === 'Enter') {
                e.preventDefault();
                addPreset();
              }
            }}
            placeholder="e.g. 12"
            className="w-full sm:w-36"
          />
          <Button variant="secondary" onClick={addPreset}>
            <Plus className="h-4 w-4" /> Add preset %
          </Button>
        </div>
      </div>

      <div className="rounded-xl border border-border bg-card p-6">
      <div className="flex items-center justify-between">
        <div>
          <h2 className="text-sm font-semibold text-foreground">Breakup charge heads & floor rate</h2>
          <p className="text-xs text-muted-foreground">Default GST {state.gstPercent}% · Floor rate {formatINR(state.perFloorRate)} per floor</p>
        </div>
        <Button onClick={() => setEditing({ id: '', name: '', defaultAmount: 0 })}>
          <Plus className="h-4 w-4" /> Add charge head
        </Button>
      </div>
      <div className="mt-4 overflow-x-auto">
        <table className="w-full min-w-[420px] text-left text-sm">
          <thead className="text-xs uppercase text-muted-foreground/80">
            <tr><th className="py-2">Name</th><th className="py-2">Default amount</th><th /></tr>
          </thead>
          <tbody className="divide-y divide-border">
            {state.particulars.map((p) => (
              <tr key={p.id}>
                <td className="py-2.5 font-medium text-foreground/90">{p.name}</td>
                <td className="py-2.5 text-muted-foreground">{formatINR(p.defaultAmount)}</td>
                <td className="py-2.5 text-right whitespace-nowrap">
                  <Button variant="ghost" onClick={() => setEditing(p)}>Edit</Button>
                  <Button variant="ghost" onClick={() => removeParticular(p.id)}><Trash2 className="h-4 w-4" /></Button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Modal open={!!editing} title="Charge head" onClose={() => setEditing(null)}>
        {editing && (
          <div className="space-y-4">
            <Field label="Name" required><TextInput value={editing.name} onChange={(e) => setEditing({ ...editing, name: e.target.value })} /></Field>
            <Field label="Default amount (₹)">
              <TextInput type="number" value={editing.defaultAmount || ''} onChange={(e) => setEditing({ ...editing, defaultAmount: +e.target.value })} />
            </Field>
            <div className="flex justify-end gap-2">
              <Button variant="secondary" onClick={() => setEditing(null)}>Cancel</Button>
              <Button onClick={() => { upsertParticular({ ...editing, id: editing.id || `par-${uid()}` }); setEditing(null); }}>Save</Button>
            </div>
          </div>
        )}
      </Modal>
      </div>
    </div>
  );
}

function TermsTab() {
  const { state, upsertTerms } = useStore();
  const [editing, setEditing] = useState<TermsSet | null>(null);
  return (
    <div className="max-w-3xl rounded-xl border border-border bg-card p-6">
      <div className="flex items-center justify-between">
        <h2 className="text-sm font-semibold text-foreground">Terms & conditions sets</h2>
        <Button onClick={() => setEditing({ id: '', title: '', terms: '', isDefault: state.termsSets.length === 0 })}>
          <Plus className="h-4 w-4" /> Add set
        </Button>
      </div>
      <div className="mt-4 space-y-3">
        {state.termsSets.map((t) => (
          <div key={t.id} className="rounded-lg border border-border p-4">
            <div className="flex items-center justify-between">
              <span className="font-medium text-foreground">{t.title}</span>
              <div className="flex items-center gap-2">
                {t.isDefault && <span className="rounded-full bg-emerald-100 px-2 py-0.5 text-xs text-emerald-700">Default</span>}
                <Button variant="ghost" onClick={() => setEditing(t)}>Edit</Button>
              </div>
            </div>
            <pre className="mt-2 whitespace-pre-wrap font-sans text-xs text-muted-foreground">{t.terms.slice(0, 160)}…</pre>
          </div>
        ))}
      </div>
      <Modal open={!!editing} title="Terms set" onClose={() => setEditing(null)}>
        {editing && (
          <div className="space-y-4">
            <Field label="Title" required><TextInput value={editing.title} onChange={(e) => setEditing({ ...editing, title: e.target.value })} /></Field>
            <Field label="Terms"><TextArea rows={8} value={editing.terms} onChange={(e) => setEditing({ ...editing, terms: e.target.value })} /></Field>
            <Toggle
              checked={editing.isDefault}
              onChange={(v) => setEditing({ ...editing, isDefault: v })}
              label="Use as default for new quotations"
            />
            <div className="flex justify-end gap-2">
              <Button variant="secondary" onClick={() => setEditing(null)}>Cancel</Button>
              <Button onClick={() => {
                upsertTerms({ ...editing, id: editing.id || `terms-${uid()}` });
                if (editing.isDefault) state.termsSets.forEach((t) => { if (t.id !== editing.id && t.isDefault) upsertTerms({ ...t, isDefault: false }); });
                setEditing(null);
              }}>Save</Button>
            </div>
          </div>
        )}
      </Modal>
    </div>
  );
}

function EmployeesTab() {
  const { state, upsertEmployee } = useStore();
  const [editing, setEditing] = useState<{ id: string; name: string; designation: string; phone: string; role: string } | null>(null);
  return (
    <div className="max-w-3xl rounded-xl border border-border bg-card p-6">
      <div className="flex items-center justify-between">
        <h2 className="text-sm font-semibold text-foreground">Employees</h2>
        <Button onClick={() => setEditing({ id: '', name: '', designation: '', phone: '', role: 'Staff' })}>
          <Plus className="h-4 w-4" /> Add employee
        </Button>
      </div>
      <div className="mt-4 overflow-x-auto">
        <table className="w-full min-w-[500px] text-left text-sm">
          <thead className="text-xs uppercase text-muted-foreground/80">
            <tr><th className="py-2">Name</th><th className="py-2">Designation</th><th className="py-2">Role</th><th className="py-2">Phone</th><th /></tr>
          </thead>
          <tbody className="divide-y divide-border">
            {state.employees.map((e) => (
              <tr key={e.id}>
                <td className="py-2.5 font-medium text-foreground/90">{e.name}</td>
                <td className="py-2.5 text-muted-foreground">{e.designation}</td>
                <td className="py-2.5 text-muted-foreground">{e.role}</td>
                <td className="py-2.5 text-muted-foreground whitespace-nowrap">{e.phone}</td>
                <td className="py-2.5 text-right"><Button variant="ghost" onClick={() => setEditing(e)}>Edit</Button></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Modal open={!!editing} title="Employee" onClose={() => setEditing(null)}>
        {editing && (
          <div className="space-y-4">
            <Field label="Name" required><TextInput value={editing.name} onChange={(e) => setEditing({ ...editing, name: e.target.value })} /></Field>
            <Field label="Designation"><TextInput value={editing.designation} onChange={(e) => setEditing({ ...editing, designation: e.target.value })} /></Field>
            <Field label="Phone"><TextInput value={editing.phone} onChange={(e) => setEditing({ ...editing, phone: e.target.value })} /></Field>
            <Field label="Role">
              <Select value={editing.role} onChange={(e) => setEditing({ ...editing, role: e.target.value })}>
                {['Owner', 'Manager', 'Staff', 'Supervisor'].map((r) => <option key={r}>{r}</option>)}
              </Select>
            </Field>
            <div className="flex justify-end gap-2">
              <Button variant="secondary" onClick={() => setEditing(null)}>Cancel</Button>
              <Button onClick={() => { upsertEmployee({ ...editing, id: editing.id || `emp-${uid()}` }); setEditing(null); }}>Save</Button>
            </div>
          </div>
        )}
      </Modal>
    </div>
  );
}
