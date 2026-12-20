export type ClientType = 'B2C' | 'B2B';
export type ClientStatus = 'Active' | 'Inactive';
export type QuotationStatus = 'Pending' | 'Confirmed' | 'Cancelled' | 'Lost';
export type JobStatus = 'Pending' | 'Confirmed' | 'In Progress' | 'Completed' | 'Cancelled';
export type PricingMode = 'lump' | 'breakup';
export type PdfThemeId = 'teal' | 'professional' | 'modern' | 'corporate' | 'forest' | 'minimal';
export type PdfTemplateStyle = 'letter' | 'detailed';
export type AppThemeId = 'teal' | 'blue' | 'emerald' | 'violet' | 'amber' | 'slate';
export type AppThemeMode = 'light' | 'dark';
export type AppThemeRadius = '0.25rem' | '0.5rem' | '0.75rem' | '1rem';

export interface AppThemeSettings {
  preset: AppThemeId;
  mode: AppThemeMode;
  radius: AppThemeRadius;
}

export interface PdfSettings {
  theme: PdfThemeId;
  template: PdfTemplateStyle;
  showBreakup: boolean;
  showCftTable: boolean;
  showBankDetails: boolean;
  showUpiQr: boolean;
  showWatermark: boolean;
  watermarkText: string;
  introText: string;
  footerText: string;
  signatoryName: string;
  signatoryTitle: string;
}

export interface CompanyDetails {
  name: string;
  ownerName: string;
  phone: string;
  email: string;
  address: string;
  city: string;
  state: string;
  pincode: string;
  gstin: string;
  pan: string;
  website: string;
  tagline: string;
  logoUrl: string;
}

export interface BankDetails {
  accountName: string;
  bank: string;
  branch: string;
  accountNumber: string;
  accountType: string;
  ifsc: string;
  upi: string;
}

export interface Employee {
  id: string;
  name: string;
  designation: string;
  phone: string;
  role: string;
}

export interface VehicleType {
  id: string;
  name: string;
  capacityCft: number;
  active: boolean;
}

export interface ItemCategory {
  id: string;
  name: string;
}

export interface InventoryItem {
  id: string;
  categoryId: string;
  name: string;
  cft: number;
  active: boolean;
}

export interface Particular {
  id: string;
  name: string;
  defaultAmount: number;
}

export interface TermsSet {
  id: string;
  title: string;
  terms: string;
  isDefault: boolean;
}

export interface Client {
  id: string;
  type: ClientType;
  name: string;
  businessName: string;
  contactPerson: string;
  phone: string;
  email: string;
  address: string;
  city: string;
  gstNumber: string;
  panNumber: string;
  source: string;
  status: ClientStatus;
  createdAt: string;
}

export interface QuotationLine {
  id: string;
  name: string;
  qty: number;
  cftEach: number;
}

export interface BreakupLine {
  id: string;
  particular: string;
  amount: number;
}

export interface Quotation {
  id: string;
  number: string;
  clientId: string;
  date: string;
  fromAddress: string;
  fromCity: string;
  toAddress: string;
  toCity: string;
  movementDate: string;
  movementStartTime?: string;
  movementEndTime?: string;
  movementType: string;
  loadingFloor: number;
  loadingLift: boolean;
  deliveryFloor: number;
  deliveryLift: boolean;
  storageNeeded: boolean;
  paymentMode: string;
  vehicleName: string;
  coverType: string;
  supervisorId: string;
  lines: QuotationLine[];
  manualCft: number;
  pricingMode: PricingMode;
  lumpAmount: number;
  breakup: BreakupLine[];
  perFloorRate: number;
  discount: number;
  gstPercent: number;
  advance: number;
  status: QuotationStatus;
  terms: string;
  createdAt: string;
}

export interface Payment {
  id: string;
  date: string;
  amount: number;
  mode: string;
  reference: string;
}

export interface Job {
  id: string;
  number: string;
  quotationId: string;
  clientId: string;
  supervisor: string;
  status: JobStatus;
  amount: number;
  advance: number;
  movementDate: string;
  fromAddress: string;
  toAddress: string;
  vehicleName: string;
  payments: Payment[];
}

export interface CommunicationLog {
  id: string;
  clientId: string;
  channel: 'WhatsApp' | 'Email' | 'Manual';
  sender: string;
  message: string;
  documentType: string;
  sentOn: string;
}

export interface AppState {
  company: CompanyDetails;
  bank: BankDetails;
  gstPercent: number;
  perFloorRate: number;
  discountPresets: number[];
  quotePrefix: string;
  quotationSeq: number;
  jobSeq: number;
  employees: Employee[];
  categories: ItemCategory[];
  items: InventoryItem[];
  vehicles: VehicleType[];
  particulars: Particular[];
  termsSets: TermsSet[];
  clients: Client[];
  quotations: Quotation[];
  jobs: Job[];
  communications: CommunicationLog[];
  pdfSettings: PdfSettings;
  appTheme: AppThemeSettings;
}
