# Database Schema (v1)

This is the reference schema for the Travel Management Platform. It is implemented with EF Core (code-first) on **Neon PostgreSQL**. The EF Core configurations and migrations in `src/TravelManagement.Infrastructure/Persistence` are the source of truth once they exist; this document explains the design and must be kept in sync.

See also: [Architecture overview](architecture.md) · [ADR-0001 Multi-tenancy](adr/0001-multi-tenant-shared-database.md) · [ADR-0006 Booking items](adr/0006-generic-booking-items.md)

---

## 1. Conventions

| Topic | Convention | Why |
|---|---|---|
| Primary keys | `id uuid`, generated in .NET with `Guid.CreateVersion7()` | Time-ordered UUIDs index well (unlike random v4), can be created before saving, and can't be guessed like sequential integers |
| Naming | `snake_case` tables and columns (`EFCore.NamingConventions`), plural table names | PostgreSQL folds unquoted names to lower case; snake_case avoids quoting everywhere |
| Tenant column | `tenant_id uuid not null` on every tenant-owned table (marked **T** below) | Shared-database multi-tenancy |
| Audit fields | `created_at timestamptz`, `created_by uuid null`, `updated_at timestamptz null`, `updated_by uuid null` | Set automatically by an EF interceptor |
| Soft delete | `is_deleted boolean default false`, `deleted_at timestamptz null` on business entities (marked **SD**) | Recoverable deletes and history; hidden by a global query filter |
| Concurrency | PostgreSQL system column `xmin` mapped as a row version | Detects lost updates without an extra column |
| Timestamps | Always `timestamptz`, stored in UTC | No time-zone ambiguity. Calendar dates (birth date, travel date) use `date`. |
| Money | `numeric(18,2)` amount + `char(3)` ISO 4217 currency code | Exact decimal arithmetic; never `float` |
| Enums | Stored as `text` (e.g. `'confirmed'`) with a `check` constraint | Readable in SQL, safe to reorder in code |
| Strings | `varchar(n)` with explicit max lengths; `citext` for emails | Validation at both API and DB level; case-insensitive email uniqueness |
| Flexible data | `jsonb` only for data that varies by type and isn't filtered on (e.g. booking item details) | Flexibility without losing relational integrity for core fields |
| Foreign keys | Always indexed. Delete behaviour is stated explicitly (default: `RESTRICT`) | Prevents accidental cascades; soft delete is the normal path |

Legend used below: **T** = tenant-owned (`tenant_id`), **SD** = soft delete, **A** = audit fields. Every table has audit fields unless stated otherwise.

---

## 2. Entity-relationship diagram

```mermaid
erDiagram
    TENANTS ||--o{ USERS : "has"
    TENANTS ||--o{ CUSTOMERS : "has"
    TENANTS ||--o{ TRAVEL_PACKAGES : "offers"
    TENANTS ||--o{ BOOKINGS : "owns"

    USERS ||--o{ USER_ROLES : ""
    ROLES ||--o{ USER_ROLES : ""
    ROLES ||--o{ ROLE_PERMISSIONS : ""
    PERMISSIONS ||--o{ ROLE_PERMISSIONS : ""
    USERS ||--o{ REFRESH_TOKENS : "signs in with"
    USERS ||--o| STAFF_PROFILES : "is staff"
    USERS |o--o| CUSTOMERS : "portal login"

    CUSTOMERS ||--o{ TRAVELERS : "books for"
    TRAVELERS ||--o{ TRAVEL_DOCUMENTS : "holds"
    TRAVEL_DOCUMENTS }o--o| STORED_FILES : "scan"

    DESTINATIONS ||--o{ PACKAGE_DESTINATIONS : ""
    TRAVEL_PACKAGES ||--o{ PACKAGE_DESTINATIONS : ""
    TRAVEL_PACKAGES ||--o{ PACKAGE_ITINERARY_DAYS : "itinerary"
    TRAVEL_PACKAGES ||--o{ TOUR_DEPARTURES : "scheduled as"

    CUSTOMERS ||--o{ BOOKINGS : "places"
    TOUR_DEPARTURES |o--o{ BOOKINGS : "for"
    USERS |o--o{ BOOKINGS : "agent"
    BOOKINGS ||--o{ BOOKING_TRAVELERS : ""
    TRAVELERS ||--o{ BOOKING_TRAVELERS : ""
    BOOKINGS ||--o{ BOOKING_ITEMS : "contains"
    SUPPLIERS |o--o{ BOOKING_ITEMS : "provides"

    BOOKINGS ||--o{ INVOICES : "billed by"
    INVOICES ||--o{ INVOICE_LINES : ""
    BOOKINGS ||--o{ PAYMENTS : "paid by"
    INVOICES |o--o{ PAYMENTS : "settles"

    USERS ||--o{ NOTIFICATIONS : "receives"
```

`audit_logs` and `stored_files` relate to many tables by `(entity_type, entity_id)` or by nullable foreign keys, and are left out of the diagram for readability.

---

## 3. Tables

### 3.1 Platform and tenancy

#### `tenants` (platform-level, SD)
| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| name | varchar(200) | Agency display name |
| slug | varchar(63) **unique** | URL-safe identifier, lower case |
| status | text | `trial`, `active`, `suspended`, `closed` |
| plan | text | `free` for now; subscription billing comes later |
| default_currency | char(3) | e.g. `LKR`, `USD` |
| time_zone | varchar(64) | IANA, e.g. `Asia/Colombo` |
| settings | jsonb | Branding, invoice prefix, notification preferences |

### 3.2 Identity and access

#### `users` (SD)
| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK → tenants **null** | `null` only for platform admins |
| email | citext **unique** | Globally unique; one user belongs to one tenant in v1 |
| email_confirmed | boolean | |
| password_hash | varchar(512) | ASP.NET Core Identity `PasswordHasher` (PBKDF2) |
| first_name, last_name | varchar(100) | |
| phone | varchar(32) null | E.164 format |
| status | text | `invited`, `active`, `locked`, `disabled` |
| failed_login_count | int | Lockout support |
| lockout_until | timestamptz null | |
| last_login_at | timestamptz null | |
| security_stamp | uuid | Changes on password/role change to invalidate sessions |

Index: `(tenant_id)`.

#### `roles` / `permissions` / `role_permissions` / `user_roles`
| Table | Columns | Notes |
|---|---|---|
| roles | id, name **unique**, scope (`platform`/`tenant`), is_system | Seeded: PlatformAdmin, Owner, Admin, Manager, Agent, Accountant, Customer |
| permissions | id, code **unique** (e.g. `bookings.create`), description | Seeded from code |
| role_permissions | role_id FK, permission_id FK, PK(role_id, permission_id) | Cascade on role delete |
| user_roles | user_id FK, role_id FK, PK(user_id, role_id) | Cascade on user delete |

System roles are global (shared by all tenants). Tenant-specific custom roles can be added later by adding a nullable `tenant_id` to `roles`.

#### `refresh_tokens`
| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| user_id | uuid FK → users | Cascade delete |
| token_hash | char(64) **unique** | SHA-256 of the token; the raw token is never stored |
| family_id | uuid | All rotations of one sign-in share a family |
| expires_at | timestamptz | |
| revoked_at | timestamptz null | |
| replaced_by_id | uuid null | Rotation chain |
| created_by_ip, user_agent | varchar | For security review |

Indexes: `(user_id)`, `(family_id)`. No audit/soft-delete columns; expired rows are purged by a scheduled job.

#### `staff_profiles` (T, SD)
| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK | |
| user_id | uuid FK → users **unique** | 1:1 with a staff user |
| job_title | varchar(100) | |
| branch | varchar(100) null | |
| commission_rate | numeric(5,2) null | For agents |

### 3.3 Customers and travelers

#### `customers` (T, SD)
The person or company that books and pays.

| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK | |
| code | varchar(20) | Human-friendly, e.g. `C-000123`. **unique(tenant_id, code)** |
| type | text | `individual`, `company` |
| first_name, last_name / company_name | varchar | |
| email | citext null | **unique(tenant_id, email)** where not null and not deleted |
| phone | varchar(32) null | |
| address | jsonb null | line1, line2, city, region, postal_code, country |
| nationality | char(2) null | ISO 3166-1 alpha-2 |
| user_id | uuid FK → users null **unique** | Set when the customer accepts a mobile app invite |
| notes | text null | |

Indexes: `(tenant_id, last_name)`; trigram GIN index on `(first_name || ' ' || last_name || ' ' || coalesce(email,''))` for search (`pg_trgm`).

#### `travelers` (T, SD)
A person who travels. A customer can book for themselves, family members or employees.

| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK | |
| customer_id | uuid FK → customers | Restrict delete |
| first_name, middle_name, last_name | varchar(100) | As on the passport |
| date_of_birth | date | |
| gender | text null | |
| nationality | char(2) | |
| is_primary | boolean | The customer themselves |

Index: `(tenant_id, customer_id)`.

#### `travel_documents` (T, SD)
| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK | |
| traveler_id | uuid FK → travelers | Restrict delete |
| type | text | `passport`, `visa`, `national_id`, `other` |
| number_encrypted | text | **Encrypted** with ASP.NET Core Data Protection |
| number_last4 | varchar(4) | Shown in lists instead of the full number |
| issuing_country | char(2) | |
| destination_country | char(2) null | For visas |
| issue_date, expiry_date | date | |
| visa_type, entries | varchar null | Visa-specific |
| status | text | `valid`, `pending`, `expired`, `rejected` |
| file_id | uuid FK → stored_files null | Scan of the document |

Indexes: `(tenant_id, traveler_id)`, `(tenant_id, expiry_date)` for expiry reminders.

### 3.4 Catalog

#### `destinations` (T, SD)
| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK | Each agency curates its own list |
| country_code | char(2) | |
| city | varchar(100) null | |
| name | varchar(150) | **unique(tenant_id, name)** |

#### `travel_packages` (T, SD)
| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK | |
| code | varchar(20) | **unique(tenant_id, code)** |
| name | varchar(200) | |
| summary | varchar(500) | |
| description | text | Markdown |
| duration_days | smallint | `check > 0` |
| base_price | numeric(18,2) | Per person |
| currency | char(3) | |
| status | text | `draft`, `published`, `archived` |
| cover_image_id | uuid FK → stored_files null | |
| inclusions, exclusions | jsonb | Lists of strings |

Index: `(tenant_id, status)`.

#### `package_destinations`
Join table: `package_id` FK, `destination_id` FK, `sort_order`. PK `(package_id, destination_id)`. Cascade on package delete.

#### `package_itinerary_days` (T)
| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK | |
| package_id | uuid FK → travel_packages | Cascade delete |
| day_number | smallint | **unique(package_id, day_number)** |
| title | varchar(200) | |
| description | text | |
| meals | jsonb | e.g. `["breakfast","dinner"]` |
| accommodation_note | varchar(300) null | |

#### `tour_departures` (T, SD)
A scheduled run of a package with dates, capacity and price.

| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK | |
| package_id | uuid FK → travel_packages | Restrict delete |
| start_date, end_date | date | `check end_date >= start_date` |
| capacity | int | `check > 0` |
| seats_booked | int | `check seats_booked <= capacity`; updated in the booking transaction |
| price | numeric(18,2) null | Overrides the package base price |
| currency | char(3) | |
| status | text | `scheduled`, `open`, `full`, `departed`, `cancelled` |

Index: `(tenant_id, package_id, start_date)`.

### 3.5 Bookings

#### `bookings` (T, SD)
| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK | |
| reference | varchar(20) | e.g. `TM-2026-000123`. **unique(tenant_id, reference)** |
| customer_id | uuid FK → customers | Restrict delete |
| departure_id | uuid FK → tour_departures null | Null for custom (tailor-made) trips |
| agent_id | uuid FK → users null | Staff member responsible |
| status | text | `draft`, `pending`, `confirmed`, `cancelled`, `completed` |
| travel_start, travel_end | date null | |
| subtotal, discount, tax, total | numeric(18,2) | `total = subtotal - discount + tax` |
| currency | char(3) | |
| amount_paid | numeric(18,2) | Maintained from payments |
| notes | text null | |
| confirmed_at, cancelled_at | timestamptz null | |
| cancellation_reason | varchar(500) null | |

Indexes: `(tenant_id, status, created_at desc)`, `(tenant_id, customer_id)`, `(tenant_id, departure_id)`, `(tenant_id, travel_start)`.

#### `booking_travelers`
Join table: `booking_id` FK (cascade), `traveler_id` FK (restrict), `is_lead`, `price` numeric(18,2) null. PK `(booking_id, traveler_id)`. Includes `tenant_id` for filtering.

#### `booking_items` (T, SD)
One line per product in a booking: hotel stay, flight, transfer, activity, and so on. See [ADR-0006](adr/0006-generic-booking-items.md).

| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK | |
| booking_id | uuid FK → bookings | Cascade delete |
| type | text | `accommodation`, `flight`, `transport`, `activity`, `insurance`, `other` |
| supplier_id | uuid FK → suppliers null | |
| description | varchar(300) | |
| start_at, end_at | timestamptz null | Filterable dates stay as real columns |
| quantity | int | |
| unit_cost, unit_price | numeric(18,2) | Cost to agency / price to customer |
| currency | char(3) | |
| supplier_reference | varchar(100) null | PNR, hotel confirmation number |
| status | text | `requested`, `confirmed`, `cancelled` |
| details | jsonb | Type-specific: flight segments, room type, pickup point... |

Indexes: `(tenant_id, booking_id)`, `(tenant_id, type, start_at)`.

#### `suppliers` (T, SD)
| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK | |
| type | text | `hotel`, `airline`, `transport`, `activity`, `other` |
| name | varchar(200) | **unique(tenant_id, type, name)** |
| contact_name, email, phone | varchar null | |
| address | jsonb null | |

### 3.6 Finance

#### `invoices` (T, SD)
| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK | |
| number | varchar(30) | e.g. `INV-2026-0001`. **unique(tenant_id, number)** |
| booking_id | uuid FK → bookings | Restrict delete |
| customer_id | uuid FK → customers | Denormalised for reporting |
| status | text | `draft`, `issued`, `partially_paid`, `paid`, `void` |
| issue_date, due_date | date | |
| subtotal, tax, total, amount_paid | numeric(18,2) | |
| currency | char(3) | |
| pdf_file_id | uuid FK → stored_files null | Generated PDF |

Indexes: `(tenant_id, status, due_date)`, `(tenant_id, booking_id)`.

#### `invoice_lines` (T)
`id`, `tenant_id`, `invoice_id` FK (cascade), `description`, `quantity`, `unit_price`, `tax_rate` numeric(5,2), `line_total`, `sort_order`.

#### `payments` (T)
Payments are never soft-deleted or edited after success; corrections are recorded as refunds.

| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK | |
| booking_id | uuid FK → bookings | Restrict delete |
| invoice_id | uuid FK → invoices null | |
| type | text | `payment`, `refund` |
| method | text | `card`, `bank_transfer`, `cash`, `other` |
| amount | numeric(18,2) | `check > 0` |
| currency | char(3) | |
| status | text | `pending`, `succeeded`, `failed`, `refunded` |
| provider | text null | `stripe` |
| provider_reference | varchar(255) null | **unique(provider, provider_reference)** where not null |
| idempotency_key | varchar(100) null | **unique(tenant_id, idempotency_key)** where not null |
| paid_at | timestamptz null | |

Indexes: `(tenant_id, booking_id)`, `(tenant_id, status, paid_at)`.

### 3.7 Supporting tables

#### `stored_files` (T, SD)
Metadata only; file contents live in object storage. See [ADR-0007](adr/0007-object-storage.md).

| Column | Type | Notes |
|---|---|---|
| id | uuid PK | |
| tenant_id | uuid FK | |
| storage_key | varchar(500) **unique** | `tenants/{tenantId}/{category}/{uuid}`; never derived from the user's file name |
| original_file_name | varchar(255) | Sanitised; used only for downloads |
| content_type | varchar(100) | From content sniffing, not the client header |
| size_bytes | bigint | |
| sha256 | char(64) | Integrity and de-duplication |
| category | text | `travel_document`, `package_image`, `invoice_pdf`, `other` |
| uploaded_by | uuid FK → users | |

#### `notifications` (T)
`id`, `tenant_id`, `user_id` FK (cascade), `type`, `title`, `body`, `data` jsonb, `channel` (`in_app`, `email`, `push`), `read_at` null, `sent_at` null.
Index: `(user_id, read_at)`.

#### `audit_logs` (T, append-only)
`id`, `tenant_id` null, `user_id` null, `entity_type`, `entity_id`, `action` (`created`, `updated`, `deleted`, `login`, ...), `changes` jsonb (old/new values, with sensitive fields masked), `ip_address`, `occurred_at`.
Index: `(tenant_id, entity_type, entity_id)`, `(tenant_id, occurred_at desc)`. No updates or deletes from the application.

---

## 4. Multi-tenancy rules

1. Every table marked **T** has `tenant_id uuid not null` with a foreign key to `tenants` (`RESTRICT`).
2. Every index on a **T** table starts with `tenant_id` (or with a foreign key that is already tenant-scoped), so queries stay fast as tenants grow.
3. Business uniqueness is always scoped: `unique(tenant_id, code)`, never `unique(code)`. The exceptions are values that are globally unique by nature: `users.email`, `stored_files.storage_key`, `refresh_tokens.token_hash`.
4. EF Core global query filters apply `tenant_id = currentTenant` (and `is_deleted = false`) automatically. `IgnoreQueryFilters()` is only allowed in platform-admin code paths and must be covered by tests.
5. Child rows (e.g. `booking_items`) carry their own `tenant_id` even though it could be derived from the parent. This keeps filters simple and makes a future switch to row-level security possible.

---

## 5. Sensitive data

| Data | Where | Protection |
|---|---|---|
| Passwords | `users.password_hash` | One-way hash (PBKDF2 + salt). Never logged or returned. |
| Refresh tokens | `refresh_tokens.token_hash` | Only the SHA-256 hash is stored |
| Passport / visa numbers | `travel_documents.number_encrypted` | Application-level encryption (Data Protection API, keys outside the database). Only `number_last4` is shown in lists. Decryption is permission-checked and audited. |
| Document scans | Object storage | Private bucket, tenant-prefixed keys, short-lived signed download URLs, access audited |
| Personal data (names, DOB, contact details) | customers, travelers | Tenant isolation, role-based access, masked in `audit_logs` and logs |
| Payment card data | **Not stored** | Handled entirely by Stripe; only the Stripe reference is stored |

---

## 6. Delete behaviour summary

| Relationship | On delete |
|---|---|
| Tenant → anything | `RESTRICT` (tenants are closed, not deleted) |
| Booking → booking_items, booking_travelers | `CASCADE` (part of the aggregate) |
| Invoice → invoice_lines | `CASCADE` |
| Package → itinerary days, package_destinations | `CASCADE` |
| User → refresh_tokens, user_roles, notifications | `CASCADE` |
| All other foreign keys | `RESTRICT`. Business records are soft-deleted instead. |

---

## 7. Size estimate (Neon free tier)

Neon Free allows about 0.5 GB per project. A demo dataset of 5 tenants × (2,000 customers, 5,000 travelers, 10,000 bookings, 30,000 booking items, 20,000 payments) is roughly **150–250 MB** including indexes, so it fits comfortably. File contents are kept in object storage, not in the database.

---

## 8. Module coverage check

| Module (P6) | Main use cases | Served by |
|---|---|---|
| Customers & travelers | Create customer, add family members, search | customers, travelers, trigram index |
| Packages & itineraries | Build package with day-by-day plan | travel_packages, package_itinerary_days, destinations |
| Departures | Schedule dates, track seats | tour_departures |
| Bookings | Book a departure or custom trip, add hotels/flights/transfers | bookings, booking_travelers, booking_items, suppliers |
| Documents | Record passport/visa, upload scans, expiry reminders | travel_documents, stored_files, expiry index |
| Invoices & payments | Issue invoice, record/online payment, refund | invoices, invoice_lines, payments |
| Notifications | In-app and email reminders | notifications |
| Reports | Revenue, bookings by status/period, outstanding invoices | Indexed bookings, invoices, payments |
| Staff management | Invite staff, assign roles | users, roles, user_roles, staff_profiles |
| Tenant onboarding | Agency sign-up | tenants, users |
