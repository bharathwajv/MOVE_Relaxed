import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import type { AppState, AppThemeSettings, BankDetails, Client, CompanyDetails, Job, PdfSettings, Quotation } from './types';
import { demoState } from './demo';
import { uid } from './lib';
import { applyAppTheme, loadSavedAppTheme } from './lib/app-theme';

interface Store {
  state: AppState;
  saveCompany: (c: CompanyDetails) => void;
  saveBank: (b: BankDetails) => void;
  savePdfSettings: (p: PdfSettings) => void;
  saveAppTheme: (t: AppThemeSettings) => void;
  saveDiscountPresets: (presets: number[]) => void;
  upsertClient: (c: Client) => void;
  upsertQuotation: (q: Quotation) => void;
  nextQuotationNumber: () => string;
  confirmQuotation: (id: string) => Job | undefined;
  updateJob: (job: Job) => void;
  upsertEmployee: (e: AppState['employees'][number]) => void;
  upsertVehicle: (v: AppState['vehicles'][number]) => void;
  removeVehicle: (id: string) => void;
  upsertItem: (i: AppState['items'][number]) => void;
  removeItem: (id: string) => void;
  upsertCategory: (c: AppState['categories'][number]) => void;
  upsertParticular: (p: AppState['particulars'][number]) => void;
  removeParticular: (id: string) => void;
  upsertTerms: (t: AppState['termsSets'][number]) => void;
  logCommunication: (entry: Omit<AppState['communications'][number], 'id' | 'sentOn'>) => void;
}

const StoreContext = createContext<Store | null>(null);

export function StoreProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<AppState>(() => ({
    ...demoState,
    appTheme: loadSavedAppTheme(),
  }));

  useEffect(() => {
    applyAppTheme(state.appTheme);
  }, [state.appTheme]);

  const patch = useCallback((fn: (s: AppState) => AppState) => {
    setState((s) => fn({ ...s }));
  }, []);

  const store = useMemo<Store>(
    () => ({
      state,
      saveCompany: (company) => patch((s) => ({ ...s, company })),
      saveBank: (bank) => patch((s) => ({ ...s, bank })),
      savePdfSettings: (pdfSettings) => patch((s) => ({ ...s, pdfSettings })),
      saveAppTheme: (appTheme) => patch((s) => ({ ...s, appTheme })),
      saveDiscountPresets: (discountPresets) => patch((s) => ({ ...s, discountPresets })),
      upsertClient: (c) =>
        patch((s) => {
          const exists = s.clients.some((x) => x.id === c.id);
          return {
            ...s,
            clients: exists
              ? s.clients.map((x) => (x.id === c.id ? c : x))
              : [{ ...c, createdAt: new Date().toISOString() }, ...s.clients],
          };
        }),
      upsertQuotation: (q) =>
        patch((s) => {
          const exists = s.quotations.some((x) => x.id === q.id);
          return {
            ...s,
            quotations: exists
              ? s.quotations.map((x) => (x.id === q.id ? q : x))
              : [{ ...q, createdAt: new Date().toISOString() }, ...s.quotations],
          };
        }),
      nextQuotationNumber: () => {
        const fy = (() => {
          const d = new Date();
          const y = d.getFullYear();
          return d.getMonth() >= 3 ? `${y}-${(y + 1) % 100}` : `${y - 1}-${y % 100}`;
        })();
        const num = String(state.quotationSeq + 1).padStart(3, '0');
        return `${state.quotePrefix}/${fy}-${num}`;
      },
      confirmQuotation: (id) => {
        let created: Job | undefined;
        patch((s) => {
          const q = s.quotations.find((x) => x.id === id);
          if (!q || s.jobs.some((j) => j.quotationId === id)) return s;
          const supervisorEmp = s.employees.find((e) => e.id === q.supervisorId);
          const job: Job = {
              id: uid(),
              number: `JOB-${String(s.jobSeq + 1).padStart(3, '0')}`,
              quotationId: q.id,
              clientId: q.clientId,
              supervisor: supervisorEmp?.name ?? '',
              status: 'Confirmed',
              amount: 0,
              advance: q.advance,
              movementDate: q.movementDate,
              fromAddress: q.fromAddress,
              toAddress: q.toAddress,
              vehicleName: q.vehicleName,
              payments: [],
            };
          created = job;
          return {
            ...s,
            quotations: s.quotations.map((x) => (x.id === id ? { ...x, status: 'Confirmed' as const } : x)),
            jobs: [job, ...s.jobs],
            jobSeq: s.jobSeq + 1,
          };
        });
        return created;
      },
      updateJob: (job) =>
        patch((s) => ({ ...s, jobs: s.jobs.map((j) => (j.id === job.id ? job : j)) })),
      upsertEmployee: (e) =>
        patch((s) => ({
          ...s,
          employees: s.employees.some((x) => x.id === e.id)
            ? s.employees.map((x) => (x.id === e.id ? e : x))
            : [...s.employees, e],
        })),
      upsertVehicle: (v) =>
        patch((s) => ({
          ...s,
          vehicles: s.vehicles.some((x) => x.id === v.id)
            ? s.vehicles.map((x) => (x.id === v.id ? v : x))
            : [...s.vehicles, v],
        })),
      removeVehicle: (id) => patch((s) => ({ ...s, vehicles: s.vehicles.filter((v) => v.id !== id) })),
      upsertItem: (i) =>
        patch((s) => ({
          ...s,
          items: s.items.some((x) => x.id === i.id)
            ? s.items.map((x) => (x.id === i.id ? i : x))
            : [...s.items, i],
        })),
      removeItem: (id) => patch((s) => ({ ...s, items: s.items.filter((i) => i.id !== id) })),
      upsertCategory: (c) =>
        patch((s) => ({
          ...s,
          categories: s.categories.some((x) => x.id === c.id)
            ? s.categories.map((x) => (x.id === c.id ? c : x))
            : [...s.categories, c],
        })),
      upsertParticular: (p) =>
        patch((s) => ({
          ...s,
          particulars: s.particulars.some((x) => x.id === p.id)
            ? s.particulars.map((x) => (x.id === p.id ? p : x))
            : [...s.particulars, p],
        })),
      removeParticular: (id) =>
        patch((s) => ({ ...s, particulars: s.particulars.filter((p) => p.id !== id) })),
      upsertTerms: (t) =>
        patch((s) => ({
          ...s,
          termsSets: s.termsSets.some((x) => x.id === t.id)
            ? s.termsSets.map((x) => (x.id === t.id ? t : x))
            : [...s.termsSets, t],
        })),
      logCommunication: (entry) =>
        patch((s) => ({
          ...s,
          communications: [
            { ...entry, id: uid(), sentOn: new Date().toISOString() },
            ...s.communications,
          ],
        })),
    }),
    [state, patch]
  );

  return <StoreContext.Provider value={store}>{children}</StoreContext.Provider>;
}

export function useStore(): Store {
  const ctx = useContext(StoreContext);
  if (!ctx) throw new Error('useStore must be used inside StoreProvider');
  return ctx;
}

export const jobStatusFlow = ['Pending', 'Confirmed', 'In Progress', 'Completed', 'Cancelled'];

export const currency = '₹';
