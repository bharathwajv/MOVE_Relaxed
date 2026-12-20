# MoveRelaxed — Repository & Change Summary

This document summarizes **all features available in the repository** and **all recent enhancements** completed in `UI/`.

---

## 1. Repository Overview

- **`UI/`** — Vite + React 18 + TypeScript + Tailwind CSS frontend for **MoveRelaxed** (multi-tenant packers & movers SaaS).
- **`UI/packers-movers-saas-user-stories.md`** — Full v1 product specification & epics (US-1.1 through US-7.10).
- **`UI/API_DOC.md`** — REST API documentation (v1) aligned with the UI.
- **`API/`** — Placeholder directory for backend implementation.

### Core Modules Available in `UI/src/`

| Module | File(s) | Capabilities |
|---|---|---|
| App Shell & Routing | `src/App.tsx`, `src/components/Shell.tsx` | Login / Onboarding / App state switching, sidebar navigation, cross-screen navigation event (`goto-quotation` with preselected client) |
| Auth & Onboarding | `src/components/Login.tsx`, `src/components/Onboarding.tsx` | Demo login and company registration flow |
| Dashboard | `src/components/Dashboard.tsx` | Summary KPIs for clients, quotations, jobs, upcoming moves, balance due |
| Clients | `src/components/Clients.tsx` | B2B/B2C client creation/edit modal, search & type tabs, **paginated table view**, per-row **Generate quote** action, Client Detail modal (Quotations / Jobs / Communication tabs) |
| Quotations | `src/components/Quotations.tsx`, `src/components/ClientSearchSelect.tsx` | 5-step Quotation Wizard (Client, Movement, Inventory & Vehicle, Pricing, Terms & Review), **debounced searchable client dropdown**, manual CFT + auto-suggested vehicle with utilization %, lump-sum / itemised breakup pricing, **paginated table view**, WhatsApp / Email share modal |
| PDF Generation & Viewer | `src/lib/pdf-engine.ts`, `src/components/pdf/QuotationPdfDocument.tsx`, `src/components/pdf/QuotationPdfModal.tsx` | Client-side WASM PDF generation via **pdfcn** + **Forme** (`@formepdf/react`, `@formepdf/core`), live interactive preview modal, theme & layout switching, UPI payment QR code, optional CFT inventory Page 2, diagonal watermark, direct PDF download & print |
| Jobs & Payments | `src/components/Jobs.tsx` | Status filter, summary cards (Pending / Confirmed / Balance due), **paginated table view**, supervisor assignment, vehicle update, multi-entry payment tracking |
| Admin Configuration | `src/components/Admin.tsx` | Tabs for Company, Bank, **PDF Template**, Vehicles, Items & Categories, Charge Heads, Terms Sets, Employees |
| State & Helpers | `src/store.tsx`, `src/types.ts`, `src/demo.ts`, `src/lib.ts`, `src/components/ui.tsx` | React Context store with demo data, INR formatting, Indian amount-in-words, CFT/vehicle/quotation total calculations, shared UI primitives including `Pagination` |

---

## 2. Recent Changes Completed

### A. PDF Viewer & Download Enhancement (`pdfcn` + Forme WASM)
- **Dependencies added** in `UI/package.json`: `@formepdf/react`, `@formepdf/core`, `qrcode`, `@types/qrcode`.
- **Extracted `pdfcn` Forme registry components & themes** into `UI/src/components/pdf/`, `UI/src/lib/`, and `UI/src/types/` (including `page-header`, `page-footer`, `page-number`, `page-break`, `heading`, `text`, `badge`, `card`, `divider`, `key-value`, `table`, `section`, `stack`, `signature`, `qrcode`, `watermark`, `keep-together`, `alert`, plus `professional`, `modern`, `corporate`, `forest`, `minimal` theme presets).
- **Bundled NotoSans fonts** (`UI/public/fonts/NotoSans-Regular.ttf` and `NotoSans-Bold.ttf`) so the Indian Rupee symbol (`₹`) renders natively in generated PDFs.
- **Created `UI/src/lib/pdf-engine.ts`**: Lazily initializes Forme WASM via `@formepdf/core/worker`, caches font bytes, provides 6 PDF theme presets (`MoveRelaxed Teal`, `Professional`, `Modern`, `Corporate`, `Forest`, `Minimal`), and exports download/print/formatting helpers.
- **Created `UI/src/components/pdf/QuotationPdfDocument.tsx`**: Vector A4 quotation template with branded header, GSTIN/PAN strip, status badge, addressee card, quotation summary, movement/vehicle card, lump-sum or breakup charges table, totals & amount in words, bank details with scannable **UPI QR code**, side-by-side Terms & Conditions + signatory block, optional diagonal watermark, fixed footer (`Page X of Y`), and optional **Page 2 CFT inventory & vehicle utilization sheet**.
- **Created `UI/src/components/pdf/QuotationPdfModal.tsx`**: Live iframe PDF preview modal with template switch (`Letter` / `Detailed + CFT`), theme picker with swatches, section toggles (`Breakup`, `CFT Page`, `Bank`, `UPI QR`, `Watermark`), file size & render time pill, loading/retry states, and **Download PDF / Print / Open / Share / Confirm & create job** actions.
- **Added `useQuotationPdfDownloader`** for 1-click PDF downloads from the Quotations list and Client Detail → Quotations tab.
- **Added Admin → PDF Template tab** (`UI/src/components/Admin.tsx`) backed by `PdfSettings` in `types.ts`, `demo.ts`, and `store.tsx`.

### B. Client Form & Table Updates
- **Removed Address field** from the Add/Edit Client modal (`UI/src/components/Clients.tsx`).
- **Defaulted Client Source to `Other`** in `blank()` client creation state (`UI/src/components/Clients.tsx`).
- **Replaced Status column** in the Clients table with a **Generate quote** button column.
- Clicking **Generate quote** dispatches `goto-quotation` with the `client.id` detail; `UI/src/App.tsx` passes `initialClientId` into `Quotations`, which immediately opens the Quotation Wizard with that client preselected.

### C. Paginated Table Views (Clients, Quotations, Jobs)
- **Added reusable `Pagination` component** in `UI/src/components/ui.tsx` displaying:
  - Range summary (`Showing X–Y of Z`)
  - Rows-per-page selector (`5`, `10`, `20`, `50`)
  - `Prev`, numbered page window, and `Next` controls
- **Clients table** (`UI/src/components/Clients.tsx`): Paginated (default `10` rows/page); resets to page `1` when type tab or search changes.
- **Quotations table** (`UI/src/components/Quotations.tsx`): Paginated (default `10` rows/page); resets to page `1` when status filter or search changes.
- **Jobs table** (`UI/src/components/Jobs.tsx`): Paginated (default `10` rows/page); resets to page `1` when status filter changes.

### D. Debounced Searchable Client Dropdown in Quotation Wizard
- **Created `UI/src/components/ClientSearchSelect.tsx`**:
  - Replaces the static `<Select>` for client selection in step 0 of `QuotationWizard` (`UI/src/components/Quotations.tsx`).
  - **Debounces input by `300ms`** and calls `searchClientsApi(query, fallbackClients, page, pageSize, signal)` when the user types **more than 3 characters** (`>= 4` chars).
  - Supports cancellation via `AbortController` to prevent stale race conditions.
  - Uses `VITE_API_BASE_URL` (`GET /clients?search=...&page=1&pageSize=20`) when configured, with an async in-memory fallback for local/demo mode.
  - Displays a hint while `1–3` characters are typed, loading spinner during fetch, empty state, and clear button.

### E. Supervisor on Quotation & PDF + Company Logo in Admin Settings
- **Added `supervisorId` to `Quotation`** (`UI/src/types.ts`, `UI/src/demo.ts`):
  - Added a **Supervisor** dropdown in step 1 (*Movement*) of the Quotation Wizard (`UI/src/components/Quotations.tsx`) showing employee name, designation, and phone.
  - Shown in the Quotation Wizard *Review* summary (step 4).
  - Carried over automatically into the created `Job` on quotation confirmation (`UI/src/store.tsx`).
  - Rendered inside the **Quotation Summary** card in the generated PDF (`UI/src/components/pdf/QuotationPdfDocument.tsx`, wired through `UI/src/components/pdf/QuotationPdfModal.tsx`).
- **Added `logoUrl` to `CompanyDetails`** (`UI/src/types.ts`, `UI/src/demo.ts`):
  - Added logo upload, preview thumbnail, and remove controls in both **Admin → Company** and **Admin → PDF Template** (`UI/src/components/Admin.tsx`), synced to `state.company.logoUrl`.
  - Rendered cleanly inside a rounded white frame in the PDF branded header using Forme `<Image>` (`UI/src/components/pdf/QuotationPdfDocument.tsx`).

### F. Fixed Bottom Sign-Out Sidebar & Restyled Dashboard
- **Fixed sidebar layout (`UI/src/components/Shell.tsx`)**: Made the desktop sidebar `lg:sticky lg:top-0 lg:h-screen lg:shrink-0` with `overflow-y-auto` on `<nav>` so **Sign out** always stays fixed at the bottom of the viewport even on tall pages like Admin Configuration.
- **Restyled Dashboard (`UI/src/components/Dashboard.tsx`)**:
  - Header banner showing company logo (or icon), GSTIN, location, active PDF theme, and quick action buttons (`Clients`, `New quotation`).
  - Interactive 4-card KPI grid (Total Clients with B2B/B2C split, Quotations this month with pending count & value, Active Jobs with upcoming count, Outstanding Balance with collection %).
  - **Quotation Pipeline** breakdown with progress bars & conversion rate.
  - **Recent Quotations** summary table and **Upcoming Movements (Next 14 Days)** list showing vehicle & supervisor.
  - **Collections Overview** bar, **Admin Setup Checklist** (fixed logo check to inspect `company.logoUrl` instead of `website`) with completion %, and **Configuration Snapshot** card.

### G. shadcn/ui Migration & Configurable Theme Settings
- **Added shadcn/ui setup**: `UI/components.json`, `UI/src/lib/utils.ts` (`cn` helper), updated `UI/tailwind.config.js` with `darkMode: ['class']`, CSS variable tokens, `borderRadius`, and `tailwindcss-animate`.
- **Installed packages**: `clsx`, `tailwind-merge`, `class-variance-authority`, `tailwindcss-animate`, `@radix-ui/react-dialog`, `@radix-ui/react-label`, `@radix-ui/react-switch`, `@radix-ui/react-slot`, `@radix-ui/react-tabs`.
- **Created shadcn/ui primitives** under `UI/src/components/ui/`: `button.tsx`, `badge.tsx`, `card.tsx`, `dialog.tsx`, `input.tsx`, `label.tsx`, `switch.tsx`, `textarea.tsx`, `tabs.tsx`, `table.tsx`, and barrel `index.ts`.
- **Updated `UI/src/components/ui.tsx`** to wrap shadcn/ui primitives so all existing forms, modals, toggles, buttons, badges, and pagination inherit Radix accessibility and live CSS variable theming.
- **Created theme engine (`UI/src/lib/app-theme.ts` + `UI/src/index.css`)**:
  - 6 configurable color presets (`teal`, `blue`, `emerald`, `violet`, `amber`, `slate`)
  - Light / Dark color mode (`.dark` class) with quick toggle in the sidebar
  - 4 corner radius presets (`Sharp`, `Rounded`, `Soft`, `Pill`)
  - Persisted in `localStorage` and wired through `StoreProvider` (`appTheme`, `saveAppTheme`).
- **Added Admin → Theme tab** (`UI/src/components/Admin.tsx`) with color preset cards, mode toggle, radius picker, reset button, and live component preview. Migrated Admin tab bar to shadcn `Tabs`.
- **Migrated screens to semantic theme tokens** (`bg-background`, `bg-card`, `text-foreground`, `text-muted-foreground`, `border-border`, `bg-primary`, `bg-sidebar`, etc.) across `Shell`, `Dashboard`, `Clients`, `Quotations`, `Jobs`, `Admin`, `ClientSearchSelect`, `Login`, `Onboarding`, and `QuotationPdfModal`.

### H. Minimal Light Sidebar & Inset Shell Layout
- **Restyled `UI/src/components/Shell.tsx` and `UI/src/index.css`** to match a clean minimalist light sidebar + floating rounded inset content panel:
  - Fixed-height sticky light sidebar with brand mark, collapse toggle, **Quick Actions** menu search, grouped **Menu** section (`Settings` label for Admin), crisp active pill card, and pinned bottom user profile + light/dark toggle + **Sign out**.
  - Floating rounded inset main content panel with sticky breadcrumb top header (`Company / Page`), mode toggle, and initials avatar.
  - Preserved all existing navigation targets and dark-mode compatibility.

### I. Split-Card Login & Register Theme
- **Created `UI/src/components/AuthLayout.tsx`** with a rounded split-card frame: clean form column on the left and a rounded theme-tinted gradient **illustration placeholder** panel on the right (configurable via `AUTH_ILLUSTRATION_URL`).
- **Updated `UI/src/components/Login.tsx`** with stacked bold headline (*Hello, Welcome Back*), rounded inputs, *Remember me* checkbox, *Forgot Password?* link, compact *Sign In* button, and *Sign Up* footer link.
- **Updated `UI/src/components/Onboarding.tsx`** (*Create Account*) to share the same split-card layout while keeping all company onboarding fields and validation.

### J. Configurable Discount Presets & Client Transport Count
- **Added `discountPresets: number[]`** (`[5, 10, 15, 20]` default) to `UI/src/types.ts`, `UI/src/demo.ts`, and `saveDiscountPresets` in `UI/src/store.tsx`.
- **Admin → Charges tab (`UI/src/components/Admin.tsx`)**: Added a **Discount presets (%)** manager to add and remove quick-select percentage presets.
- **Quotation Wizard → Pricing tab (`UI/src/components/Quotations.tsx`)**:
  - Displays the selected client's **Transport count** (non-cancelled jobs, completed count, and previous quotations) to help decide repeat-client discounts.
  - Added clickable **Discount preset chips** below the Discount input that calculate and apply `round((subTotal + floorCharge) × pct / 100)` with a **Clear** button.

### K. Scheduler Tab (`@sushill/shadcn-scheduler`) & Quotation Time Range
- **Installed `@sushill/shadcn-scheduler@0.4.0`** and peer dependencies (`@radix-ui/react-popover`, `@radix-ui/react-toggle-group`, `@radix-ui/react-checkbox`, `@radix-ui/react-context-menu`, `react-day-picker`, `react-resizable-panels`).
  - Note: version `0.4.0` was installed because `0.4.1` references an unpublished `@shadcn-scheduler/core@*` package on npm.
- **Configured Tailwind & CSS**: Added `./node_modules/@sushill/shadcn-scheduler/dist/**/*.js` to `UI/tailwind.config.js` `content` and imported `@sushill/shadcn-scheduler/tokens` in `UI/src/index.css`.
- **Quotation time range fields**: Added optional `movementStartTime` and `movementEndTime` to `Quotation` (`UI/src/types.ts`, `UI/src/demo.ts`), added **Approx. start time** and **Approx. end time** inputs in Quotation Wizard Step 1 (*Movement*), and displayed the schedule in Step 4 (*Review*) (`UI/src/components/Quotations.tsx`).
- **Added `UI/src/components/SchedulerView.tsx` & Sidebar tab (`UI/src/components/Shell.tsx`, `UI/src/App.tsx`)**:
  - Maps active vehicles as Scheduler categories and employees/supervisors as rows (`TBD Supervisor` and `Unassigned Vehicle` fallbacks included).
  - Displays quotation move slots with custom block rendering (client name, status badge, route, quotation number, and time range).
  - Dragging or resizing a move block updates the quotation's `movementDate`, `movementStartTime`, `movementEndTime`, vehicle, and supervisor in state.
  - Includes built-in `SchedulerSettings` (visible hours, working hours, badge interaction mode, row mode).

### L. API Documentation Updates (`UI/API_DOC.md`)
- Fixed duplicated/corrupted text that existed inside Section 2 (Clients).
- Added a unified **Pagination Convention** section (`page`, `pageSize` request params and `{ data, page, pageSize, total, totalPages }` response shape).
- Updated **Clients**, **Quotations**, **Jobs**, and **Super Admin** list endpoints with pagination parameters and full example responses.
- Documented the **debounced client search** (`GET /clients?search=...&page=1&pageSize=20` triggered after `> 3` characters).
- Documented optional `address`, default `source: "Other"`, PDF query options on `GET /quotations/{id}/pdf`, and new `GET/PUT /admin/pdf-settings` endpoint.
