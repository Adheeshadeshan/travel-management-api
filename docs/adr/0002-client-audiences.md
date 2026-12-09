# ADR-0002: Web for staff, mobile for customers

- **Status:** Accepted
- **Date:** 2026-12-09
- **Linear:** CHA-5

## Context

The platform has two client applications. Each needs a clear primary audience so that its features, navigation and security model can be designed well. Agency staff do data-heavy work: tables, forms, reports. Customers mostly want to check their trip, upload documents, pay and get reminders, typically on a phone.

## Decision

- **Web (`travel-management-web`)** is the **staff and admin portal**: agency Owners, Admins, Managers, Agents and Accountants, plus the Platform Admin.
- **Mobile (`travel-management-mobile`)** is the **customer app**: customers see their bookings, itineraries and invoices, upload passport and visa scans, pay, and receive notifications.
- Customers get access by **invitation** from their agency. The invite links them to their customer record and tenant.

## Consequences

**Positive**
- Each app has a focused scope and a simpler permission model.
- Large-screen workflows stay on the web; on-the-go tasks (camera uploads, push reminders) are on mobile, where they work best.
- Shows a realistic B2B2C SaaS design in the portfolio.

**Negative / trade-offs**
- Staff can't use the mobile app in v1. A staff mode could be added later.
- Customers without a smartphone have no self-service portal in v1. A customer area on the web could be added later using the same API.

## Alternatives considered

| Option | Why not chosen |
|---|---|
| Mobile for field agents/staff | Duplicates the web portal's purpose; less value for end customers |
| Both apps for all roles | Doubles the UI work and complicates navigation and permissions |
