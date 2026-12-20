import { useMemo } from 'react';
import {
  Scheduler,
  SchedulerSettings,
  type Block,
  type Resource,
} from '@sushill/shadcn-scheduler';
import { CalendarClock, FilePlus2 } from 'lucide-react';
import { useStore } from '../store';
import { Button } from './ui';
import type { Quotation } from '../types';

function parseTimeToHours(time: string | undefined, fallback: number): number {
  if (!time) return fallback;
  const [hh, mm] = time.split(':').map(Number);
  if (!Number.isFinite(hh)) return fallback;
  const mins = Number.isFinite(mm) ? mm : 0;
  return Math.min(24, Math.max(0, hh + mins / 60));
}

function hoursToTime(hours: number): string {
  const clamped = Math.min(23.75, Math.max(0, hours));
  const totalMins = Math.round(clamped * 60);
  const hh = Math.floor(totalMins / 60);
  const mm = totalMins % 60;
  return `${String(hh).padStart(2, '0')}:${String(mm).padStart(2, '0')}`;
}

function fromIsoDate(iso: string): Date {
  const [y, m, d] = iso.split('-').map(Number);
  if (!y || !m || !d) return new Date();
  return new Date(y, m - 1, d);
}

function formatHourRange(startH: number, endH: number): string {
  const fmt = (h: number) => {
    const hrs = Math.floor(h);
    const mins = Math.round((h - hrs) * 60);
    const suffix = hrs >= 12 ? 'pm' : 'am';
    const h12 = hrs % 12 === 0 ? 12 : hrs % 12;
    return mins > 0 ? `${h12}:${String(mins).padStart(2, '0')}${suffix}` : `${h12}${suffix}`;
  };
  return `${fmt(startH)} – ${fmt(endH)}`;
}

const UNASSIGNED_VEH_ID = 'veh-unassigned';
const UNASSIGNED_EMP_ID = 'emp-unassigned';

export default function SchedulerView({
  onNewQuotation,
}: {
  onNewQuotation: () => void;
}) {
  const { state, upsertQuotation } = useStore();

  const clientById = useMemo(
    () => new Map(state.clients.map((c) => [c.id, c])),
    [state.clients]
  );

  const quotationById = useMemo(
    () => new Map(state.quotations.map((q) => [q.id, q])),
    [state.quotations]
  );

  const categories = useMemo<Resource[]>(() => {
    const activeVehicles = state.vehicles.filter((v) => v.active);
    const list: Resource[] = activeVehicles.map((v, idx) => ({
      id: v.id,
      name: v.name,
      colorIdx: idx % 8,
      kind: 'category',
    }));
    list.push({
      id: UNASSIGNED_VEH_ID,
      name: 'Unassigned Vehicle',
      colorIdx: 7,
      kind: 'category',
    });
    return list;
  }, [state.vehicles]);

  const employees = useMemo<Resource[]>(() => {
    const staffPool = [
      ...state.employees.map((e) => ({
        id: e.id,
        name: e.name,
        avatar: e.name
          .split(' ')
          .filter(Boolean)
          .slice(0, 2)
          .map((p) => p[0]?.toUpperCase())
          .join(''),
      })),
      { id: UNASSIGNED_EMP_ID, name: 'TBD Supervisor', avatar: 'TB' },
    ];

    const list: Resource[] = [];
    categories.forEach((cat) => {
      staffPool.forEach((emp) => {
        list.push({
          id: `${cat.id}::${emp.id}`,
          name: emp.name,
          categoryId: cat.id,
          avatar: emp.avatar,
          colorIdx: cat.colorIdx,
          kind: 'employee',
        });
      });
    });
    return list;
  }, [categories, state.employees]);

  const scheduledQuotes = useMemo(
    () =>
      state.quotations.filter(
        (q) => q.movementDate && q.status !== 'Cancelled' && q.status !== 'Lost'
      ),
    [state.quotations]
  );

  const blocks = useMemo<Block[]>(() => {
    return scheduledQuotes.map((q) => {
      const matchedVehicle = state.vehicles.find(
        (v) => v.active && v.name === q.vehicleName
      );
      const catId = matchedVehicle?.id ?? UNASSIGNED_VEH_ID;
      const empBaseId =
        q.supervisorId && state.employees.some((e) => e.id === q.supervisorId)
          ? q.supervisorId
          : UNASSIGNED_EMP_ID;
      const client = clientById.get(q.clientId);
      const clientLabel = client
        ? client.type === 'B2B'
          ? client.businessName || client.name
          : client.name
        : 'Client';
      const startH = parseTimeToHours(q.movementStartTime, 9);
      const rawEndH = parseTimeToHours(q.movementEndTime, startH + 4);
      const endH = rawEndH > startH ? rawEndH : Math.min(23.5, startH + 1);

      return {
        id: q.id,
        categoryId: catId,
        employeeId: `${catId}::${empBaseId}`,
        date: q.movementDate,
        startH,
        endH,
        employee: `${q.number || 'Draft'} · ${clientLabel}`,
        status: q.status === 'Confirmed' ? 'published' : 'draft',
      };
    });
  }, [scheduledQuotes, state.vehicles, state.employees, clientById]);

  const initialDate = useMemo(() => {
    if (scheduledQuotes.length === 0) return new Date();
    const sorted = [...scheduledQuotes].sort((a, b) =>
      a.movementDate.localeCompare(b.movementDate)
    );
    return fromIsoDate(sorted[0].movementDate);
  }, [scheduledQuotes]);

  const handleBlocksChange = (nextBlocks: Block[]) => {
    nextBlocks.forEach((b) => {
      const q = quotationById.get(b.id);
      if (!q) return;

      const nextDate = b.date;
      const nextStart = hoursToTime(b.startH);
      const nextEnd = hoursToTime(b.endH);
      const nextVehicle = state.vehicles.find((v) => v.id === b.categoryId);
      const empSuffix = b.employeeId.includes('::')
        ? b.employeeId.split('::')[1]
        : b.employeeId;
      const nextSupervisorId =
        empSuffix && empSuffix !== UNASSIGNED_EMP_ID ? empSuffix : q.supervisorId;

      const changed =
        nextDate !== q.movementDate ||
        nextStart !== (q.movementStartTime ?? '09:00') ||
        nextEnd !== (q.movementEndTime ?? '13:00') ||
        (nextVehicle && nextVehicle.name !== q.vehicleName) ||
        nextSupervisorId !== q.supervisorId;

      if (changed) {
        const updated: Quotation = {
          ...q,
          movementDate: nextDate,
          movementStartTime: nextStart,
          movementEndTime: nextEnd,
          vehicleName: nextVehicle ? nextVehicle.name : q.vehicleName,
          supervisorId: nextSupervisorId,
        };
        upsertQuotation(updated);
      }
    });
  };

  const confirmedCount = scheduledQuotes.filter((q) => q.status === 'Confirmed').length;
  const pendingCount = scheduledQuotes.filter((q) => q.status === 'Pending').length;

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="flex items-center gap-2 text-xl font-semibold text-foreground">
            <CalendarClock className="h-5 w-5 text-primary" /> Scheduler
          </h1>
          <p className="text-sm text-muted-foreground">
            Approximate move dates & time slots from quotations. Drag or resize blocks to reschedule.
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <span className="rounded-full border border-border bg-card px-3 py-1 text-xs font-medium text-foreground">
            {scheduledQuotes.length} scheduled
          </span>
          <span className="rounded-full bg-emerald-100 px-3 py-1 text-xs font-medium text-emerald-800 dark:bg-emerald-900/40 dark:text-emerald-300">
            {confirmedCount} confirmed
          </span>
          <span className="rounded-full bg-amber-100 px-3 py-1 text-xs font-medium text-amber-800 dark:bg-amber-900/40 dark:text-amber-300">
            {pendingCount} pending
          </span>
          <Button size="sm" onClick={onNewQuotation}>
            <FilePlus2 className="h-4 w-4" /> New quotation
          </Button>
        </div>
      </div>

      <div className="overflow-hidden rounded-xl border border-border bg-card shadow-sm">
        <div className="h-[680px] min-h-[520px] w-full overflow-x-auto">
          <Scheduler
            categories={categories}
            employees={employees}
            shifts={blocks}
            onShiftsChange={handleBlocksChange}
            initialView="week"
            initialDate={initialDate}
            config={{
              labels: {
                category: 'Vehicle',
                employee: 'Supervisor',
                shift: 'Move',
                staff: 'Fleet & Crew',
                roster: 'Move Schedule',
                addShift: 'Schedule Move',
                draft: 'Pending',
                published: 'Confirmed',
                selectStaff: 'Select supervisor',
                categories: 'Vehicles',
              },
              defaultSettings: {
                visibleFrom: 6,
                visibleTo: 22,
              },
            }}
            footerSlot={({ onSettingsChange }) => (
              <SchedulerSettings onSettingsChange={onSettingsChange} />
            )}
            slots={{
              block: ({ block, isDraft, onDoubleClick }) => {
                const q = quotationById.get(block.id);
                const client = q ? clientById.get(q.clientId) : undefined;
                const clientName = client
                  ? client.type === 'B2B'
                    ? client.businessName || client.name
                    : client.name
                  : block.employee;
                const route =
                  q && (q.fromCity || q.toCity)
                    ? `${q.fromCity || '—'} → ${q.toCity || '—'}`
                    : '';

                return (
                  <div
                    onDoubleClick={onDoubleClick}
                    className={`flex h-full w-full flex-col justify-center overflow-hidden rounded-md border px-2 py-1 text-[11px] leading-tight transition ${
                      isDraft
                        ? 'border-dashed border-amber-500/70 bg-amber-50 text-amber-950 dark:bg-amber-950/50 dark:text-amber-100'
                        : 'border-primary/40 bg-primary/15 text-foreground dark:bg-primary/25'
                    }`}
                  >
                    <div className="flex items-center justify-between gap-1">
                      <span className="truncate font-semibold">{clientName}</span>
                      <span className="shrink-0 text-[9px] font-medium opacity-75">
                        {isDraft ? 'Pending' : 'Confirmed'}
                      </span>
                    </div>
                    {route && <span className="truncate text-[10px] opacity-80">{route}</span>}
                    <span className="truncate text-[9px] opacity-70">
                      {q?.number ? `${q.number} · ` : ''}
                      {formatHourRange(block.startH, block.endH)}
                    </span>
                  </div>
                );
              },
            }}
          />
        </div>
      </div>
    </div>
  );
}
