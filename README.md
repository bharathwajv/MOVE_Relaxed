# MoveRelaxed

A lean, operations-focused management app for packers & movers companies. MoveRelaxed lets a moving business manage clients, create professional quotations with automatic vehicle suggestions, track jobs through to completion, and record payments — all from a single clean dashboard.

> **Current status: UI demo.** The full interface runs on in-memory sample data and resets on reload. The backend contract is fully specified in [`API_DOC.md`](./API_DOC.md) and ready to be wired up.

## Features

### Dashboard
- Summary cards: clients, quotations this month, confirmed jobs, upcoming moves (next 7 days), outstanding balance
- Setup checklist to get a new company quote-ready

### Clients
- B2C (individual) and B2B (business) client types with type-specific fields
- Minimal mandatory fields: only a name (B2C) or business name (B2B) plus phone — email, GST and PAN are optional but format-checked when filled
- Search, status filters, duplicate-phone warning
- Client detail view with Quotations, Jobs and Communication history tabs
- One-click "Create quotation" to continue the flow

### Quotations
- **5-step wizard** (Client → Movement → Inventory & Vehicle → Pricing → Terms & Review) with Previous/Next navigation and clickable steps; saves from any step
- Auto-generated quotation numbers in a financial-year format (e.g. `074/2026-27-003`)
- **Manual-first CFT entry**: type one total volume and the vehicle is suggested automatically — the itemised per-room inventory is optional and collapsed by default
- Vehicle suggestion with capacity and a live utilization bar; fully overridable
- Lump-sum or itemised pricing with floor charges, discount, GST % and advance
- Automatic totals and amount in words (Indian lakh/crore format)
- Print-friendly, professional PDF-style quotation document
- Share via WhatsApp (prefilled deep-link message) or email; every share is logged to the client's communication history
- Confirming a quotation creates a Job with the data carried over

### Jobs
- Status flow: Pending → Confirmed → In Progress → Completed (plus Cancelled)
- Supervisor assignment from the employee list
- Multiple payment entries (Cash, GPay, IMPS, Bank Transfer, Cheque) with an auto-computed balance
- Summary cards: pending, confirmed, total balance due

### Admin Configuration
- Company details (name, address, GSTIN, PAN, tagline) — everything that appears on the PDF
- Bank & payment details shown on quotations
- Vehicle types with CFT capacities
- Inventory items grouped by categories (Drawing Room, Bedroom, Kitchen, …)
- Breakup charge heads and defaults
- Terms & conditions sets with a default
- Employees with designations and roles

## Tech Stack

- [React 18](https://react.dev) + [TypeScript](https://www.typescriptlang.org)
- [Vite](https://vitejs.dev) for the dev server and builds
- [Tailwind CSS](https://tailwindcss.com) for styling
- [lucide-react](https://lucide.dev) for icons

## Getting Started

```bash
# install dependencies
npm install

# start the dev server
npm run dev

# typecheck
npm run typecheck

# production build
npm run build
```

Then open the printed local URL in your browser. Sign in with any valid email and a password of at least 6 characters — login and registration are visual only for now and no credentials are stored.

## Roadmap

- [ ] Wire the UI to a real backend per [`API_DOC.md`](./API_DOC.md) (auth, tenants, server-side CFT/GST/numbering calculations)
- [ ] Multi-tenant data isolation
- [ ] Super Admin console (tenant management, theming, permission catalogue, role templates)
- [ ] Role-based permissions enforced server-side
- [ ] Server-generated PDFs with configurable templates
- [ ] WhatsApp Business API integration

## Project Structure

```
src/
├── App.tsx                 # screen routing (login / onboarding / app shell)
├── store.tsx               # in-memory store + React context
├── demo.ts                 # sample data (company, clients, quotations, jobs…)
├── lib.ts                  # CFT totals, vehicle suggestion, GST math, formatting
├── types.ts                # shared domain types
└── components/
    ├── Shell.tsx           # sidebar layout
    ├── Login.tsx           # sign-in screen
    ├── Onboarding.tsx      # company registration
    ├── Dashboard.tsx       # stats + setup checklist
    ├── Clients.tsx         # client list, form, detail view
    ├── Quotations.tsx      # wizard, list, preview, sharing
    ├── Jobs.tsx            # job tracking and payments
    ├── Admin.tsx           # company configuration
    └── ui.tsx              # shared form primitives (Field, Button, Modal…)
```

## License

All rights reserved. Built with [Bolt](https://bolt.new).
