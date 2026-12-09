# ADR-0007: S3-compatible object storage for files

- **Status:** Accepted
- **Date:** 2026-12-09
- **Linear:** CHA-5

## Context

The platform stores passport and visa scans, package images and generated invoice PDFs. Storing files in PostgreSQL would quickly use up Neon's free storage and slow down backups. Files containing passport data need strong access control. The budget is zero, and a credit card should ideally not be required.

## Decision

- Store file contents in **S3-compatible object storage**, starting with **Backblaze B2** (10 GB free).
- Store only file **metadata** in the `stored_files` table.
- Access storage through an **`IFileStorage`** interface in the Application layer, implemented in Infrastructure with the AWS S3 SDK. Switching to Cloudflare R2, AWS S3 or MinIO only changes configuration.
- Use a **private bucket**. Keys are random and tenant-prefixed: `tenants/{tenantId}/{category}/{uuid}`.
- **Uploads** go through the API, which checks size and type (detected from the file contents) before storing. Pre-signed upload URLs may be added later for large files.
- **Downloads** go through an authorized API endpoint that returns a signed URL valid for 5 minutes. Access to travel document files is audited.
- Local development uses MinIO in Docker or a separate dev bucket.

## Consequences

**Positive**
- Database stays small; file storage scales independently.
- Provider can be swapped without code changes.
- Signed URLs keep files private while letting clients download directly from storage.

**Negative / trade-offs**
- Another external service and set of credentials to manage.
- Deleting a record and its file isn't a single transaction; orphaned files need a cleanup job.
- Free-tier download and API-call limits apply.

## Alternatives considered

| Option | Why not chosen |
|---|---|
| Store files in PostgreSQL (`bytea`) | Uses up the 0.5 GB Neon free tier quickly |
| Cloudflare R2 | Free tier is generous, but requires a payment method on file; remains a drop-in option |
| Local disk on the API host | Render's free tier has no persistent disk |
| Supabase Storage | Only 1 GB free; adds a second backend platform |
