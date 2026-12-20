import type { Quotation, VehicleType } from './types';

export function uid(): string {
  return Math.random().toString(36).slice(2, 10) + Date.now().toString(36);
}

export function formatINR(amount: number): string {
  return '₹' + amount.toLocaleString('en-IN', { maximumFractionDigits: 0 });
}

export function formatDate(iso: string): string {
  if (!iso) return '—';
  const [y, m, d] = iso.split('-');
  return d ? `${d}-${m}-${y}` : iso;
}

export function today(): string {
  return new Date().toISOString().slice(0, 10);
}

export function totalCft(lines: { qty: number; cftEach: number }[]): number {
  return lines.reduce((sum, l) => sum + l.qty * l.cftEach, 0);
}

export function suggestVehicle(cft: number, vehicles: VehicleType[]): VehicleType | null {
  const active = vehicles.filter((v) => v.active).sort((a, b) => a.capacityCft - b.capacityCft);
  return active.find((v) => v.capacityCft >= cft) ?? active[active.length - 1] ?? null;
}

export function utilizationPct(cft: number, capacity: number): number {
  if (!capacity) return 0;
  return Math.round((cft / capacity) * 100);
}

export interface QuotationTotals {
  subTotal: number;
  floorCount: number;
  floorCharge: number;
  discount: number;
  taxable: number;
  gst: number;
  gross: number;
  balance: number;
}

export function quotationTotals(q: Quotation): QuotationTotals {
  const subTotal =
    q.pricingMode === 'lump'
      ? q.lumpAmount
      : q.breakup.reduce((s, b) => s + b.amount, 0);
  const floorCount =
    (q.loadingLift ? 0 : q.loadingFloor) + (q.deliveryLift ? 0 : q.deliveryFloor);
  const floorCharge = floorCount * q.perFloorRate;
  const discount = q.discount;
  const taxable = subTotal + floorCharge - discount;
  const gst = Math.round(taxable * (q.gstPercent / 100));
  const gross = taxable + gst;
  return {
    subTotal,
    floorCount,
    floorCharge,
    discount,
    taxable,
    gst,
    gross,
    balance: gross - q.advance,
  };
}

const ONES = [
  '', 'One', 'Two', 'Three', 'Four', 'Five', 'Six', 'Seven', 'Eight', 'Nine', 'Ten',
  'Eleven', 'Twelve', 'Thirteen', 'Fourteen', 'Fifteen', 'Sixteen', 'Seventeen',
  'Eighteen', 'Nineteen',
];
const TENS = ['', '', 'Twenty', 'Thirty', 'Forty', 'Fifty', 'Sixty', 'Seventy', 'Eighty', 'Ninety'];

function twoDigits(n: number): string {
  if (n < 20) return ONES[n];
  const t = TENS[Math.floor(n / 10)];
  const o = ONES[n % 10];
  return o ? `${t} ${o}` : t;
}

function threeDigits(n: number): string {
  const h = Math.floor(n / 100);
  const rest = n % 100;
  const parts: string[] = [];
  if (h) parts.push(`${ONES[h]} Hundred`);
  if (rest) parts.push(twoDigits(rest));
  return parts.join(' ');
}

export function amountInWords(amount: number): string {
  const n = Math.round(amount);
  if (n === 0) return 'Zero Rupees Only';
  const crore = Math.floor(n / 10000000);
  const lakh = Math.floor((n % 10000000) / 100000);
  const thousand = Math.floor((n % 100000) / 1000);
  const rest = n % 1000;
  const parts: string[] = [];
  if (crore) parts.push(`${twoDigits(crore)} Crore`);
  if (lakh) parts.push(`${twoDigits(lakh)} Lakh`);
  if (thousand) parts.push(`${twoDigits(thousand)} Thousand`);
  if (rest) parts.push(threeDigits(rest));
  return `${parts.join(' ')} Rupees Only`;
}
