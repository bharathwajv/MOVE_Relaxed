# MoveRelaxed: User Stories (v1)

**MoveRelaxed** is a lean, multi-tenant SaaS for packers & movers companies, inspired by Movemitra. Nothing is hard-coded: every company (tenant) configures its own branding, vehicles, items, taxes, terms and bank details.

## 1. Scope

**In v1**
- Tenant onboarding and multi-tenancy
- **Super Admin console:** tenant management, theming, platform settings, roles and permissions
- Client management (B2B / B2C)
- Quotation (no separate Estimate step), lump sum with optional itemised breakup
- CFT inventory with auto-suggested vehicle (editable)
- PDF generation and sharing (WhatsApp / email)
- Job / move tracking (status, supervisor, advance, balance)
- Admin configuration sidebar

**Out of v1:** Estimate module, Scheduler, Channel Partner, WhatsApp Inbox, Express Cargo, broadcasts, custom workflows beyond the permission system described in Epic 7.

## 2. Personas

| Persona | Description |
|---|---|
| Super Admin | MoveRelaxed platform operator; manages all tenants, global themes, platform settings, roles and permissions |
| Owner / Admin | Registers the company, configures it, sees all of its data |
| Staff / custom roles | Access defined by the role's permissions (default: creates clients, quotations and jobs; cannot change admin configuration) |
| End customer | Receives the quotation PDF; no login in v1 |

## 3. Core flow

`Super Admin sets up platform (themes, role templates) → Onboard company → Configure (admin) → Create Client → Create Quotation → Share PDF → Confirm → Job tracking (advance, balance, supervisor)`

---

## 4. Epics and user stories

### Epic 1: Onboarding and multi-tenancy

**US-1.1 Register a company.** As a new owner, I want an onboarding page where I enter my company details so that I can start using the product without any manual setup.
- Fields: company name, owner name, phone, email, password, address, city, state, pincode.
- Optional at onboarding: GSTIN, PAN, logo, website (can be added later).
- On submit, a new tenant is created and I become its Owner.
- Default config is seeded (see Epic 6), all editable.

**US-1.2 Tenant data isolation.** As an owner, I want my data to be invisible to other companies so that my clients and prices stay private.
- Every record (client, quotation, job, config) belongs to exactly one tenant.
- All queries are tenant-scoped; cross-tenant access is impossible via UI or API.

**US-1.3 Login and roles.** As an owner, I want to invite staff and assign them a role.
- Default roles: Owner, Manager, Staff, Supervisor (templates from Super Admin, see Epic 7).
- What each role can do is decided by its permissions, not hard-coded.
- By default only Owner can access the Admin configuration sidebar.

**US-1.4 First-run checklist.** As a new owner, I want a short checklist (add logo, add vehicles, add bank details, add terms) so that I know what to set up before my first quotation.

---

### Epic 2: Client management

**US-2.1 Create client with type.** As a user, I want to create a client as **B2B** or **B2C** so that the right fields are captured.
- Common fields: contact number\*, email\*, address, source, status (Active/Inactive toggle).
- **B2C:** client name\*.
- **B2B:** business name\*, contact person, GST number\* (required for B2B), PAN\*.
- Validation: GST format (15 chars) and PAN format (10 chars); phone and email format; duplicate phone warning.
- Inline error like "GST is required for B2B" when missing.

**US-2.2 Client list.** As a user, I want a list with tabs/filters for B2C / B2B, status, and search by name or phone, with pagination.

**US-2.3 Edit client.** As a user, I want to edit a client and see tabs for that client: **Quotations, Jobs, Communication**.

**US-2.4 Client communication history.** As a user, I want to see every PDF/message sent to a client (sender number, sent by, message, document type, sent on) and add attachments manually.

**US-2.5 Next step after creation.** As a user, after saving a new client I want a clear **"Create Quotation"** button so I can continue immediately.

---

### Epic 3: Quotation

**US-3.1 Create quotation for a client.** As a user, I want to create a quotation from the client page (or the Quotation menu by selecting a client).
- Auto-generated quotation number using a tenant-configurable format (example: `074/2026-27`, financial-year based, sequence per tenant).
- Date defaults to today; editable.
- Addressed to client (name/business, address, attention person and phone).

**US-3.2 Movement details.** As a user, I want to capture: From Address, To Address, From City, To City, Date of Movement, Movement Type (Local / Intercity / Office / International, configurable), Loading floor and Delivery floor (with lift yes/no), storage needed, and payment mode.

**US-3.3 CFT inventory.** As a user, I want to pick items from the tenant's item list (grouped by category such as Drawing Room, Bedroom, Kitchen, Automobile), enter quantity, and see per-item CFT and total CFT so that volume is calculated automatically.
- Items support free-text "other" with manual CFT.
- Total CFT updates live.

**US-3.4 Vehicle auto-suggest.** As a user, I want the system to suggest the smallest vehicle from my configured vehicle types that fits the total CFT so that I do not calculate it manually.
- Example capacities: Bolero 250, 14 ft 500, 17 ft 650, 20 ft 950 CFT (configured by tenant, not hard-coded).
- Shows vehicle capacity and utilization % (total CFT ÷ capacity).
- Editable: I can override the vehicle, or choose multiple vehicles when CFT exceeds the largest.
- Cover type (Closed / Tarpaulin covered) selectable.

**US-3.5 Pricing: lump sum with optional breakup.** As a user, I want to enter one total amount, and optionally turn on an itemised breakup.
- Default: single lump-sum amount (as in current Pune → Chennai quotation).
- Optional toggle shows rows for the tenant's configured particulars (Packing, Loading, Transportation, Unloading, plus custom charges); the sum becomes the sub total.
- Extra charges such as per-floor charge (configurable rate, e.g. ₹300 per floor) can be added.
- Discount (optional), GST % (tenant default, e.g. 5%, editable per quotation), and Gross Total computed automatically.
- Amount in words shown on the PDF.

**US-3.3b Advance.** As a user, I want to record the advance amount expected or received so that balance = Gross Total − Advance.

**US-3.6 Terms and conditions.** As a user, I want the tenant's default terms pre-filled on a quotation, editable per quotation.

**US-3.7 Status.** As a user, I want each quotation to be **Pending** or **Confirmed** (also Cancelled/Lost as optional extras).
- Confirming a quotation creates a Job (Epic 5).

**US-3.8 Edit, duplicate, version.** As a user, I want to edit a quotation, duplicate it for a similar move, and see a revision history if it was changed after sharing.

**US-3.9 Quotation list.** Filters by status, date range, client, vehicle; search by number; totals in the list.

---

### Epic 4: PDF generation and sharing

**US-4.1 Generate PDF.** As a user, I want a professional PDF of the quotation matching my existing format: header with logo and company details, "Quotation for Packing and Shifting Services", ref no and date, addressee, intro paragraph, particulars/charges table with sub total, GST and gross total, terms, bank details, and signatory block.
- Optional page with the CFT inventory table and movement details (floors, lift, vehicle).
- Tenant can choose between templates (Lump-sum letter style / Detailed with CFT).
- No "demo" watermark in production; watermark only for trial tenants (configurable).

**US-4.2 Share via WhatsApp.** As a user, I want to send the PDF to the client's phone on WhatsApp (via WhatsApp deep link in v1, with API integration as a later option) with a configurable message template.

**US-4.3 Share via email.** As a user, I want to email the PDF to the client's email with a configurable subject and body.

**US-4.4 Download / print.** I can download the PDF.

**US-4.5 Log communications.** Every share is automatically logged in the client's Communication History.

---

### Epic 5: Job / move tracking

**US-5.1 Job from confirmed quotation.** As a user, when I confirm a quotation, a Job is created with the data carried over (client, from/to address, amount, advance, vehicle, date of movement).

**US-5.2 Job fields.** Client, Type (B2B/B2C), From Address, To Address, Amount, Advance, Balance (computed), Supervisor (from staff list), Date of Movement, Vehicle Type, Status.

**US-5.3 Job status.** Pending → Confirmed → In progress → Completed (plus Cancelled). Tenant-visible labels; the minimum required is **Pending / Confirmed** as requested.

**US-5.4 Record payments.** I can add multiple payment entries (date, amount, mode: Cash / GPay / IMPS / Bank transfer, reference) against a job, so balance updates automatically.

**US-5.5 Assign supervisor.** I can assign or change a supervisor (a staff member).

**US-5.6 Job list.** Filter by status, date of movement, supervisor, vehicle; search by client; summary cards (pending, confirmed, total balance due).

**US-5.7 Dashboard (simple).** Count of clients, quotations this month, confirmed jobs, upcoming movements (next 7 days), and outstanding balance.

---

### Epic 6: Admin configuration (separate sidebar section)

Everything shown on the PDF and used in forms must be configurable here. **No hard-coded company data, items, vehicles or taxes.**

| Story | Configurable item |
|---|---|
| US-6.1 | **Company Details:** name, logo, address, phone(s), email, website, GSTIN, PAN, tagline/certifications text |
| US-6.2 | **Bank & Payment Details:** account name, bank, branch, account number, account type, IFSC, GPay/UPI number, QR code image |
| US-6.3 | **Vehicle Types:** name, capacity (CFT), cover options, active flag |
| US-6.4 | **Item Categories** (Drawing Room, Bedroom, Kitchen, Office, Automobile, etc.) |
| US-6.5 | **Items:** name, category, CFT value, active flag; bulk import from CSV |
| US-6.6 | **Particulars:** charge heads for the optional breakup (Packing, Loading, Transportation, Unloading, custom) |
| US-6.7 | **Tax settings:** GST default %, tax-inclusive toggle, rounding |
| US-6.8 | **Terms & Conditions:** multiple saved sets, mark one as default |
| US-6.9 | **PDF Template settings:** header layout, show/hide sections (CFT table, breakup, bank, QR), footer text, signatory name and signature image, intro paragraph |
| US-6.10 | **Numbering:** quotation number prefix/format, financial-year reset |
| US-6.11 | **Movement Types, Client Sources, Job Statuses** as configurable lists |
| US-6.12 | **Message Templates:** WhatsApp and email templates with placeholders (`{client_name}`, `{quotation_no}`, `{amount}`, `{company_name}`) |
| US-6.13 | **Employees:** add staff, assign a role (from Epic 7), designation (e.g. Supervisor) |
| US-6.14 | **Floor charges / extra charge rules** (e.g. ₹ per floor without lift) |

---

### Epic 7: Super Admin (platform console)

A separate login and console for the MoveRelaxed platform operator. It is not visible to tenants and is outside tenant data isolation by design, with every action audited.

**US-7.1 Super Admin login.** As a Super Admin, I want a separate secure login (own URL, e.g. `/superadmin`) with mandatory 2FA so that platform control is protected.
- Super Admin accounts are not tied to any tenant.
- All Super Admin actions are written to an audit log (who, what, when, tenant affected).

**US-7.2 Tenant management.** As a Super Admin, I want to list, search, view, suspend, reactivate and delete tenants so that I can run the platform.
- Tenant details: company, owner, plan, status, created date, user count, usage.
- Impersonate / "view as" a tenant for support, with explicit audit entry and a visible banner.

**US-7.3 Global theming.** As a Super Admin, I want to control platform theming so that the product can be branded without code changes.
- Set default theme: primary and secondary colours, accent, font, logo, favicon, login-page background, light/dark mode.
- Create multiple named themes and set one as platform default.
- Live preview before publishing; publish and roll back to a previous version.
- Choose whether tenants may override the theme (per-tenant: allowed / not allowed / limited to logo and primary colour).
- Assign a specific theme to a specific tenant.

**US-7.4 Tenant-level theming (if allowed).** As an owner, when permitted by the Super Admin, I want to set my company's primary colour and logo so that the app and my PDFs match my brand.

**US-7.5 Platform settings.** As a Super Admin, I want to manage platform-wide settings.
- Product name and support contact, default country, currency, date format and time zone.
- Default values seeded into new tenants (GST %, terms, particulars, sample items and vehicles).
- Email and WhatsApp sender configuration, PDF watermark rule for trial tenants.
- Feature flags per tenant or plan (e.g. WhatsApp sharing, itemised breakup, job tracking).
- Plans and limits: users, quotations per month, storage.

**US-7.6 Permission catalogue.** As a Super Admin, I want a master list of permissions so that access control is consistent across all tenants.
- Permissions are grouped by module and action: `client.view | create | edit | delete`, `quotation.view | create | edit | delete | share | confirm`, `job.view | create | edit | assign_supervisor | record_payment`, `pdf.download`, `admin.company | bank | vehicles | items | terms | templates | numbering`, `employee.view | manage`, `role.manage`, `report.view`.
- New permissions can be added as the product grows, and they are off by default for existing roles.

**US-7.7 Role templates.** As a Super Admin, I want to define default role templates (Owner, Manager, Staff, Supervisor) with preset permissions so that every new tenant starts with sensible roles.
- Changing a template affects new tenants only, unless I choose to push it to selected existing tenants.
- Owner role always keeps all permissions and cannot be locked out.

**US-7.8 Tenant roles and permissions.** As an owner (or Super Admin on behalf of a tenant), I want to create, edit and delete custom roles and tick permissions per role so that I control what each employee sees and does.
- Assign one role per user (multiple roles optional later).
- Permission checks are enforced on the server for every API call, and the UI hides what the user cannot do.
- Optional data scope: "own records only" vs "all records" for clients, quotations and jobs (for example a supervisor sees only jobs assigned to them).
- Cannot delete a role that is still assigned; must reassign first.
- Changes take effect on the user's next request, with no re-login needed.

**US-7.9 User administration.** As a Super Admin, I want to search any user across tenants, reset passwords, force logout, enable/disable accounts, and view last login so that I can support customers.

**US-7.10 Platform dashboard.** As a Super Admin, I want counts of tenants (active, trial, suspended), total users, quotations and jobs created this month, and recent sign-ups.

---

## 5. Data model (summary)

- **Tenant**: id, name, plan, status, theme_id, theme_override_policy, feature_flags, settings
- **SuperAdmin**: name, email, 2FA secret (not tenant-scoped)
- **Theme**: id, name, colours, font, logo, favicon, mode, version, is_default
- **Permission**: key, module, action, description (global catalogue)
- **Role**: tenant_id (null for platform templates), name, is_template, data_scope
- **RolePermission**: role_id, permission_key
- **AuditLog**: actor, tenant_id, action, target, timestamp
- **User**: tenant_id, name, phone, email, role_id
- **Client**: tenant_id, type (B2B/B2C), name / business_name, contact_person, phone, email, address, GST, PAN, source, status
- **Item / ItemCategory / VehicleType / Particular / TermsSet / MessageTemplate / PdfTemplate**: all tenant-scoped
- **Quotation**: tenant_id, client_id, number, date, from/to address & city, movement_date, movement_type, floors/lift, vehicle(s), total_cft, utilization, pricing_mode (lump/breakup), amount lines, discount, gst%, gross_total, advance, status, terms
- **QuotationItem**: quotation_id, item_id/name, qty, cft, total_cft
- **Job**: tenant_id, quotation_id, client_id, supervisor_id, status, amount, advance, balance
- **Payment**: job_id, date, amount, mode, reference
- **CommunicationLog**: client_id, channel, sender, message, document type, sent_on

## 6. Non-functional requirements

- Multi-tenant with row-level isolation; tenant id on every table.
- Responsive web (desktop first, usable on mobile).
- PDF generation server-side, consistent output, under 5 seconds.
- Indian formats: ₹, lakh/crore grouping, DD-MM-YYYY, GSTIN/PAN validation.
- Audit fields (created by/at, updated by/at) on all records.
- Sensitive config (bank details) editable only by roles holding the `admin.bank` permission (Owner by default).
- Super Admin access: 2FA, audit logging, no access to raw passwords, impersonation always logged.
- Permissions enforced server-side (never UI-only); theme changes require no deployment.

## 7. Acceptance criteria for v1 "done"

1. A new company can onboard and send its first quotation PDF in under 10 minutes.
2. B2B client cannot be saved without GST and PAN; B2C needs only name, phone and email.
3. A quotation with 12 items shows total CFT, a suggested vehicle and utilization %, and the vehicle can be changed.
4. The PDF can show either a lump sum or an itemised breakup, and every header, logo, bank and terms field comes from configuration.
5. The PDF can be shared by WhatsApp and email, and each share appears in the client's communication history.
6. Confirming a quotation creates a job with supervisor, advance and balance, and payments update the balance.
7. Two tenants cannot see each other's data.
8. A Super Admin can log in separately, change the platform theme (with preview and rollback), and see it applied to tenants without a deployment.
9. A Super Admin or owner can create a role with chosen permissions, assign it to a user, and the user's access changes immediately, both in the UI and at the API.

## 8. Open questions

1. Single vehicle only per quotation, or multiple vehicles?
2. Should quotation numbers reset every financial year (April to March)?
3. WhatsApp: simple click-to-chat link in v1, or official WhatsApp Business API?
4. Should the customer be able to accept the quotation online (a link), or is confirmation always done by staff?
5. Pricing plans for tenants (free trial, per-user)? Affects the watermark and limits.
6. Languages: English only, or Tamil on PDFs too?
7. Should tenant owners be allowed to create custom roles themselves, or only choose from Super Admin templates?
8. Is impersonating a tenant acceptable for support, or should it need the owner's approval?
9. Should theming also apply to the PDFs (colours, fonts), or only to the app UI?
