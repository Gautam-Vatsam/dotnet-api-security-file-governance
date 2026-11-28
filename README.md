# .NET API Security & File Governance

A portfolio reference implementation showing an ASP.NET Core 8 security middleware pipeline, structured error responses, request correlation, security headers, rate limiting, file signature validation, private storage and a React + TypeScript admin interface.

> Demonstration project. Local demo sign-in is enabled only in Development. It is not an audited upload gateway or production malware scanner. Keep uploaded content private, enforce authenticated resource-level authorization, run malware scanning, and review the deployment checklist before exposing it to users.

## Included

- Correlation ID middleware and structured request logging with sensitive-header redaction.
- Global exception middleware returning RFC 7807 Problem Details without leaking exception internals.
- Security headers middleware (HSTS/CSP in production, no-sniff, frame protections, referrer policy).
- Request guard middleware for content length, methods and upload route constraints.
- Built-in ASP.NET Core authentication/authorization middleware with resource-level file policies.
- Rate limiting for API and upload endpoints.
- Upload validation by extension, MIME and actual magic bytes for PDF, PNG, JPEG and DOCX.
- Generated storage identifiers, SHA-256 integrity metadata and private file storage outside wwwroot.
- Download authorization, safe content disposition and audit records.
- React + TypeScript UI for uploads, file listing, secure downloads and recent audit events.

## Run locally

Requirements: .NET 8 SDK, Node.js 20+, Docker Desktop.

1. Start SQL Server: docker compose up -d sql.
2. Start API: dotnet restore SecurityGovernance.sln and dotnet run --project src/Security.Api.
3. Start UI: cd frontend, npm install, npm run dev.
4. Open http://localhost:5173.

The Development-only demo session button signs in a local demo principal. It is unavailable outside Development. Set ASPNETCORE_ENVIRONMENT=Development only for local work.

The database schema is created with EnsureCreated for the portfolio sample. Replace this with reviewed EF Core migrations for deployment.

## Security pipeline

The configured order is deliberately explicit:

1. Correlation ID.
2. Exception handling.
3. HTTPS redirection / HSTS (non-development).
4. Security headers.
5. CORS.
6. Rate limiting.
7. Authentication.
8. Authorization.
9. Request guard and endpoint execution.

File content validation is a service used by the upload endpoint, not a generic middleware that buffers every request body. Middleware handles route-wide upload request limits; the file validator verifies signature, type and size; the storage abstraction persists accepted files privately.

## Supported upload sample types

- PDF (%PDF-)
- PNG (8-byte PNG signature)
- JPEG (SOI signature)
- DOCX (ZIP container signature; production should inspect the package structure and scan for malware)

Magic-byte checks are one layer, not a malware scan. ZIP-based formats can be polyglots or malformed archives. Production should use a maintained AV scanning service, quarantine, archive-bomb controls and content disarm/reconstruction where appropriate.

## Production hardening

- Replace Development demo sign-in with trusted OIDC/JWT validation and centralized identity.
- Add tenant/user ownership predicates to every file query. The demo uses a single local demo principal and no multi-tenant isolation.
- Store files in private Azure Blob Storage with managed identity; never make the container public.
- Add malware scanning and quarantine workflow before marking uploads available.
- Tune request body limits, rate limits, CORS, CSP, TLS, proxy forwarding and log retention for deployment.
- Use resource-based authorization for individual documents; global roles alone are insufficient.
- Use EF Core migrations, integration tests for malicious payloads, and concurrency testing.

## CI

GitHub Actions restores and builds the .NET solution and runs the TypeScript production build.
