# ADR-0009: Stripe in test mode for payments

- **Status:** Accepted
- **Date:** 2026-12-09
- **Linear:** CHA-5

## Context

Customers need to pay invoices online, and staff need to record offline payments (cash, bank transfer). The portfolio should demonstrate a realistic online payment flow without handling real money or card data.

## Decision

- Integrate **Stripe** using **test mode only** (free, no business verification needed).
- Use **Stripe Checkout or Payment Intents**, so card details are entered on Stripe-hosted UI and **never touch our servers** (keeps us out of PCI DSS scope).
- Confirm payments through **Stripe webhooks** (signature-verified), not through client redirects alone.
- Payment endpoints require an `Idempotency-Key` to prevent double charges.
- Hide the provider behind an **`IPaymentGateway`** interface, so a local provider (for example PayHere for Sri Lanka) can be added later.
- Offline payments (cash, bank transfer) are recorded by staff without a provider.

## Consequences

**Positive**
- A realistic, end-to-end payment flow at no cost.
- Strong security posture: no card data stored or processed by the API.
- Provider can be swapped or added later.

**Negative / trade-offs**
- Test mode only; real payments would need business verification and accepting Stripe's fees.
- Webhooks need a public URL. The deployed Render API provides one; locally, the Stripe CLI forwards events.

## Alternatives considered

| Option | Why not chosen |
|---|---|
| PayHere (Sri Lanka) | Good local option; sandbox available. Can be added later behind `IPaymentGateway` |
| PayPal | Less developer-friendly for this flow |
| Manual payments only | Misses an important part of a real travel platform |
