# MoveRelaxed — API Documentation (v1)

Base URL: `https://api.moverelaxed.com/v1` (replace with your backend)
Auth: `Authorization: Bearer <jwt>` on every endpoint except `/auth/*`.
All request/response bodies are JSON. Multi-tenancy: the tenant is derived from the JWT — never pass `tenant_id` in the body.

---

## Pagination Convention (Clients, Quotations, Jobs)

All list endpoints accept:

| Query param | Type | Default | Constraints | Description |
|---|---|---|---|---|
| `page` | integer | `1` | `>= 1` | 1-indexed page number to fetch |
| `pageSize` | integer | `10` | `1..100` | Number of records requested per page (UI offers `5`, `10`, `20`, `50`) |

All paginated list endpoints respond with:

```json
{
  "data": [ ... ],
  "page": 1,
  "pageSize": 10,
  "total": 57,
  "totalPages": 6
}
```

> `data` always contains at most `pageSize` records corresponding to the requested `page`. `totalPages = Math.max(1, Math.ceil(total / pageSize))`.

---

## 1. Auth

### POST /auth/register — company onboarding (US-1.1)
```json
// Request
{
  "companyName": "Acme Packers", "ownerName": "Rajesh Kumar",
  "phone": "+919840012345", "email": "rajesh@acme.in", "password": "secret1",
  "address": "14 Gandhi Road", "city": "Chennai", "state": "Tamil Nadu", "pincode": "600040",
  "gstin": "33ABCDE1234F1Z5",          // optional
  "pan": "ABCDE1234F"                  // optional
}
// Response 201
{ "token": "<jwt>", "tenant": { "id": "t_1", "name": "Acme Packers" },
  "user": { "id": "u_1", "role": "owner" } }
```
Creates the tenant, seeds default config (vehicles, items, particulars, terms, GST 5%, per-floor rate ₹300, PDF template defaults), makes this user Owner.

### POST /auth/login
`{ "email": "...", "password": "..." }` → `{ "token": "<jwt>", "user": {...}, "tenant": {...} }`
Super Admins log in at `POST /auth/login?scope=superadmin` (2FA: return `{ "otpRequired": true }` first, then verify `POST /auth/2fa` with `{ code }`).

### POST /auth/invite — Owner invites staff (US-1.3)
`{ "name", "phone", "email", "roleId" }` → `201 { "inviteUrl" }`

---

## 2. Clients

| Method | Path | Notes |
|---|---|---|
| GET | `/clients?type=B2B&status=Active&search=&page=1&pageSize=10` | **Paginated list & debounced autocomplete search** |
| POST | `/clients` | create (`source` defaults to `"Other"`, `address` optional / removed from Add Client modal) |
| GET | `/clients/{id}` | detail |
| PUT | `/clients/{id}` | update |
| GET | `/clients/{id}/quotations?page=1&pageSize=10` | client's quotations |
| GET | `/clients/{id}/jobs?page=1&pageSize=10` | client's jobs |
| GET | `/clients/{id}/communications?page=1&pageSize=10` | share history |
| POST | `/clients/{id}/communications` | manual log entry / attachment |

### Paginated request & response example (`GET /clients?page=1&pageSize=10`)
```json
{
  "data": [
    {
      "id": "c_1",
      "type": "B2B",
      "name": "",
      "businessName": "Zentra Technologies Pvt Ltd",
      "contactPerson": "Arun Prasad",
      "phone": "+919841077889",
      "email": "arun@zentra.com",
      "address": "",
      "city": "Chennai",
      "gstNumber": "33AABCU9603R1ZM",
      "panNumber": "AABCU9603R",
      "source": "Other",
      "status": "Active",
      "transportCount": 3,
      "createdAt": "2026-11-18T09:30:00Z"
    }
  ],
  "page": 1,
  "pageSize": 10,
  "total": 42,
  "totalPages": 5
}
```

### Searchable client dropdown (Quotation Wizard)
- UI triggers `GET /clients?search=<query>&page=1&pageSize=20` with a **300ms debounce** when the user types **more than 3 characters** (`query.trim().length > 3`).
- Matches case-insensitively across `name`, `businessName`, `contactPerson`, `phone`, `email`, and `city`.
- Returns the standard paginated envelope `{ data, page, pageSize, total, totalPages }`.
- Clients table includes a **Generate quote** action per row (replacing the status column in the list UI) that opens the Quotation Wizard with that `clientId` preselected.

### Server-side validation (must enforce)
- B2C: `name`, `phone` required.
- B2B: `businessName`, `phone` required. `gstNumber`/`panNumber` optional, but if present validate format:
  - GST regex: `^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[0-9A-Z]{3}$` (15 chars)
  - PAN regex: `^[A-Z]{5}[0-9]{4}[A-Z]{1}$` (10 chars)
  - Error `422`:
    ```json
    { "error": { "field": "gstNumber", "message": "GST format is invalid" } }
    ```
- `address` is optional (not collected in the Add/Edit client popup).
- `source` defaults to `"Other"` when omitted.
- `email` optional; if present, validate format.
- Duplicate phone for the same tenant → `422 { "error": { "field": "phone", "message": "Duplicate phone" } }`.

---

## 3. Quotations

| Method | Path | Notes |
|---|---|---|
| GET | `/quotations?status=&from=&to=&clientId=&vehicle=&search=&page=1&pageSize=10` | **Paginated list** with totals |
| POST | `/quotations` | create (number auto-generated server-side) |
| GET | `/quotations/{id}` | detail incl. items |
| PUT | `/quotations/{id}` | edit (increments `revision`, keep history) |
| POST | `/quotations/{id}/duplicate` | copy for a similar move |
| POST | `/quotations/{id}/confirm` | sets status Confirmed, creates Job (idempotent) |
| POST | `/quotations/{id}/cancel` / `/lost` | optional statuses |
| GET | `/quotations/{id}/pdf?theme=teal&template=detailed&showBreakup=true&showCftTable=true&showBankDetails=true&showUpiQr=true&showWatermark=false` | returns `application/pdf` (optional server-side fallback; UI generates PDFs client-side via `pdfcn` + Forme WASM) |
| POST | `/quotations/{id}/share` | `{ "channel": "whatsapp" \| "email", "message?" }` → logs communication |

### Paginated request & response example (`GET /quotations?page=1&pageSize=10&status=Pending`)
```json
{
  "data": [
    {
      "id": "q_1",
      "number": "074/2026-27-003",
      "clientId": "c_1",
      "status": "Pending",
      "revision": 0,
      "fromCity": "Chennai",
      "toCity": "Hyderabad",
      "movementDate": "2027-01-05",
      "totals": {
        "subTotal": 34000,
        "floorCharge": 900,
        "discount": 0,
        "gst": 1745,
        "grossTotal": 36645,
        "advance": 10000,
        "balance": 26645
      },
      "totalCft": 242,
      "vehicle": { "name": "14 ft Truck", "capacityCft": 500, "utilization": 48 }
    }
  ],
  "page": 1,
  "pageSize": 10,
  "total": 28,
  "totalPages": 3
}
```

### Create/update request
```json
{
  "clientId": "c_1", "date": "2026-12-20",
  "manualCft": 420,                    // manual total volume; takes precedence over lines
  "fromAddress": "3B, Lake View Apartments, Adyar", "fromCity": "Chennai",
  "toAddress": "22, Brigade Court, Whitefield", "toCity": "Bengaluru",
  "movementDate": "2026-12-28", "movementStartTime": "09:00", "movementEndTime": "14:00", "movementType": "Intercity",
  "loadingFloor": 2, "loadingLift": false, "deliveryFloor": 3, "deliveryLift": true,
  "storageNeeded": false, "paymentMode": "Bank Transfer",
  "vehicleName": "17 ft Truck", "coverType": "Closed",
  "supervisorId": "emp-1",             // optional; carried over to Job on confirm and shown on PDF
  "lines": [ { "itemId": "i_4", "name": "Double Bed", "qty": 1, "cftEach": 70 } ],  // optional
  "pricingMode": "lump",              // "lump" | "breakup"
  "lumpAmount": 34000,
  "breakup": [],                       // [{ "particular": "Packing", "amount": 8000 }]
  "perFloorRate": 300, "discount": 0, "gstPercent": 5, "advance": 10000,
  "terms": "1. 50% advance payment required..."
}
```

### Server-computed fields (never trust client values)
- `totalCft = manualCft > 0 ? manualCft : Σ(qty × cftEach)` — the manual total wins when provided; the itemised list is optional detail.
- `floorCount = (loadingLift ? 0 : loadingFloor) + (deliveryLift ? 0 : deliveryFloor)`
- `subTotal = pricingMode === 'lump' ? lumpAmount : Σ breakup.amount`
- `gross = subTotal + floorCount × perFloorRate − discount`, then `gst = round(gross × gstPercent / 100)`, `grossTotal = gross + gst` (apply tenant rounding rule)
- `balance = grossTotal − advance`
- `number`: format `{prefix}/{FY}-{seq}` e.g. `074/2026-27-001`. FY = April–March. Sequence per tenant per FY, allocated in a transaction to avoid duplicates.
- Vehicle suggestion (computed, not stored as authoritative): smallest active vehicle where `capacityCft >= totalCft`, else largest.

---

## 4. Jobs & Payments

| Method | Path | Notes |
|---|---|---|
| GET | `/jobs?status=&supervisor=&from=&to=&search=&page=1&pageSize=10` | **Paginated list** + summary metrics |
| GET | `/jobs/{id}` | detail incl. payments |
| PUT | `/jobs/{id}` | update status, supervisor, vehicle |
| POST | `/jobs/{id}/payments` | `{ date, amount, mode: "Cash"\|"GPay"\|"IMPS"\|"Bank Transfer"\|"Cheque", reference }` |
| DELETE | `/jobs/{id}/payments/{paymentId}` | void a payment |

### Paginated request & response example (`GET /jobs?page=1&pageSize=10&status=Confirmed`)
```json
{
  "data": [
    {
      "id": "job-1",
      "number": "JOB-001",
      "quotationId": "quo-1",
      "clientId": "cli-1",
      "supervisor": "Suresh Babu",
      "status": "Confirmed",
      "amount": 35700,
      "advance": 10000,
      "balance": 15700,
      "movementDate": "2026-12-28",
      "fromAddress": "3B, Lake View Apartments, Adyar",
      "toAddress": "22, Brigade Court, Whitefield",
      "vehicleName": "17 ft Truck",
      "payments": [
        { "id": "p1", "date": "2026-12-03", "amount": 10000, "mode": "GPay", "reference": "UPI/3345" }
      ]
    }
  ],
  "summary": {
    "pending": 2,
    "confirmed": 8,
    "balanceDue": 142500
  },
  "page": 1,
  "pageSize": 10,
  "total": 14,
  "totalPages": 2
}
```

`POST /quotations/{id}/confirm` creates the job with data carried over from the quotation. Balance is always server-computed: `amount − advance − Σ payments`.

---

## 4b. Dashboard (US-5.7)

### `GET /dashboard?upcomingDays=14`

Returns aggregated tenant metrics, pipeline breakdown, collections overview, upcoming movements, recent quotations, setup checklist status, and configuration snapshot.

```json
{
  "kpis": {
    "clients": { "total": 42, "b2b": 12, "b2c": 30 },
    "quotations": {
      "thisMonth": 8,
      "total": 28,
      "pending": 10,
      "confirmed": 15,
      "cancelledOrLost": 3,
      "totalValue": 945000,
      "conversionPct": 54
    },
    "jobs": {
      "active": 7,
      "upcomingCount": 3
    },
    "collections": {
      "totalJobValue": 480000,
      "collected": 310000,
      "outstanding": 170000,
      "collectionPct": 65
    }
  },
  "upcomingMovements": [
    {
      "id": "job-1",
      "number": "JOB-001",
      "clientName": "Priya Venkatesh",
      "fromCity": "Chennai",
      "toCity": "Bengaluru",
      "vehicleName": "17 ft Truck",
      "supervisor": "Suresh Babu",
      "status": "Confirmed",
      "movementDate": "2026-12-28"
    }
  ],
  "recentQuotations": [
    {
      "id": "quo-2",
      "number": "074/2026-27-002",
      "clientName": "Zentra Technologies Pvt Ltd",
      "fromCity": "Chennai",
      "toCity": "Hyderabad",
      "grossTotal": 84000,
      "status": "Pending",
      "date": "2026-12-14"
    }
  ],
  "setupChecklist": {
    "hasLogo": true,
    "hasVehicles": true,
    "hasBankDetails": true,
    "hasTerms": true,
    "hasEmployees": true,
    "completionPct": 100
  },
  "configSnapshot": {
    "activeVehicles": 4,
    "activeItems": 10,
    "gstPercent": 5,
    "perFloorRate": 300,
    "pdfTheme": "teal"
  }
}
```

---

## 5. Admin configuration (US-6.x)

All endpoints are tenant-scoped, Owner/Admin permission required (`admin.*` permission keys).

| Resource | Endpoints | Fields |
|---|---|---|
| Company | `GET/PUT /admin/company` | name, logo (`logoUrl` / multipart upload), address, phones, email, website, GSTIN, PAN, tagline |
| Bank | `GET/PUT /admin/bank` | accountName, bank, branch, accountNumber, accountType, ifsc, upi, QR image |
| App Theme | `GET/PUT /admin/theme-settings` | `preset` (`teal`\|`blue`\|`emerald`\|`violet`\|`amber`\|`slate`), `mode` (`light`\|`dark`), `radius` (`0.25rem`\|`0.5rem`\|`0.75rem`\|`1rem`) |
| PDF Template | `GET/PUT /admin/pdf-settings` | `theme` (`teal`\|`professional`\|`modern`\|`corporate`\|`forest`\|`minimal`), `template` (`letter`\|`detailed`), `showBreakup`, `showCftTable`, `showBankDetails`, `showUpiQr`, `showWatermark`, `watermarkText`, `introText`, `footerText`, `signatoryName`, `signatoryTitle` |
| Vehicles | `GET/POST/PUT/DELETE /admin/vehicles` | name, capacityCft, coverOptions, active |
| Categories | `GET/POST/DELETE /admin/item-categories` | name, sortOrder |
| Items | `GET/POST/PUT/DELETE /admin/items` | name, categoryId, cft, active; `POST /admin/items/import` (CSV) |
| Particulars | `GET/POST/PUT/DELETE /admin/particulars` | name, defaultAmount, sortOrder |
| Terms | `GET/POST/PUT/DELETE /admin/terms-sets` | title, terms, isDefault (only one default per tenant) |
| Settings | `GET/PUT /admin/settings` | gstPercent, perFloorRate, `discountPresets` (e.g. `[5, 10, 15, 20]`), quotePrefix, numbering format, movementTypes[], clientSources[], paymentModes[], message templates (WhatsApp/email with `{client_name}`, `{quotation_no}`, `{amount}`, `{company_name}` placeholders) |
| Employees | `GET/POST/PUT/DELETE /admin/employees` | name, designation, phone, roleId |
| Roles | `GET/POST/PUT/DELETE /admin/roles` | name, permissionKeys[], dataScope: "all" \| "own" |

Permission keys (catalogue, US-7.6): `client.view|create|edit|delete`, `quotation.view|create|edit|delete|share|confirm`, `job.view|create|edit|assign_supervisor|record_payment`, `pdf.download`, `admin.company|bank|vehicles|items|terms|templates|numbering`, `employee.view|manage`, `role.manage`, `report.view`.

---

## 6. Super Admin (US-7.x) — separate scope, audited

Every request here is written to the audit log: `{ actor, action, targetTenantId, timestamp }`.

| Method | Path | Notes |
|---|---|---|
| GET | `/superadmin/tenants?search=&status=&page=1&pageSize=20` | paginated list with user counts, usage |
| POST | `/superadmin/tenants` | create tenant |
| PUT | `/superadmin/tenants/{id}/suspend` \| `/activate` | status change |
| DELETE | `/superadmin/tenants/{id}` | soft delete |
| POST | `/superadmin/tenants/{id}/impersonate` | returns short-lived scoped token; always audited |
| GET/POST/PUT | `/superadmin/themes`, `/superadmin/themes/{id}/publish` | colours, font, logo, mode, isDefault; publish versions, rollback via `POST .../rollback` |
| GET/PUT | `/superadmin/settings` | product name, currency, date format, defaults seeded to new tenants, feature flags, plans & limits, watermark rule |
| GET/POST/PUT | `/superadmin/permissions` | permission catalogue (module, action, description) |
| GET/POST/PUT | `/superadmin/role-templates` | Owner/Manager/Staff/Supervisor templates with preset permission keys; `POST /superadmin/role-templates/{id}/push?tenants=a,b` |
| GET | `/superadmin/users?search=&page=1&pageSize=20` | cross-tenant user search, reset password, force logout, enable/disable |
| GET | `/superadmin/dashboard` | tenant counts by status, totals this month, recent signups |
| GET | `/superadmin/audit-log?tenantId=&actor=&from=&to=&page=1&pageSize=20` | audit trail |

---

## 7. Conventions & errors

- Auth failures: `401 { "error": "Unauthorized" }`. Permission failures: `403 { "error": "Forbidden" }`. Validation: `422 { "error": { "field", "message" } }`.
- All list endpoints accept `page` and `pageSize` and return `{ "data": [...], "page": 1, "pageSize": 10, "total": 57, "totalPages": 6 }`.
- Every record carries audit fields: `createdAt`, `createdBy`, `updatedAt`, `updatedBy`.
- Cross-tenant access must be impossible: filter by the tenant in the JWT at the data layer, never by trusting client input.
- Money is integer paise or decimal rupees consistently — pick one (recommend decimal rupees, 2 dp) and document it.
- Indian formatting (₹, lakh/crore, DD-MM-YYYY) is a client display concern; APIs return ISO dates and plain numbers.

## 8. Suggested table list (for your schema)

`tenants, users, roles, role_permissions, clients, item_categories, items, vehicle_types, particulars, terms_sets, message_templates, pdf_settings, quotations, quotation_items, jobs, payments, communication_logs, audit_logs, themes, platform_settings, role_templates`
