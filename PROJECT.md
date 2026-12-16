# PROJECT.md: ITG Service Hub (context file for the Claude Project)

## Purpose
A portfolio-grade application that demonstrates every responsibility in a full-stack/AI/GCP developer job description: core development (.NET, Node, Python, React), AI-assisted development, Google Cloud integration, quality and process, collaboration. The owner (Roland) holds a software engineering degree but is new to this stack, so explanations must be simple and concrete; he will ask questions once he sees the app running.

## What the product does
Staff create IT/business requests (tickets). AI triages each ticket (category, priority, summary, suggested team). A chatbot answers questions from a knowledge base. Agents manage status. Admins read an audit log. Roles: Requester, Agent, Admin.

## Architecture
React (frontend) -> .NET 8 API -> PostgreSQL; API -> Python FastAPI AI service -> Gemini/Vertex AI (or a built-in mock).
Planned, not built: Node.js worker on Pub/Sub for notifications, Firestore chat history, Identity-Aware Proxy, client SDK, Playwright tests.

## Hosting decision (owner's constraint)
The app is put online so an employer can test it and as a portfolio piece. **It must cost nothing: no paid plans and no credit card.** Therefore: free public demo on Render (one container, root `Dockerfile` + `render.yaml`) with a free Neon Postgres, `APP_MODE=demo` (sample data, simulated sign-in, mock AI, rate limiting). Google Cloud Run / Vertex AI / Google sign-in stay in the repo as documented, not-live options. Free-tier limits change: re-check before relying on them (see docs/deployment.md, ADR 0004).

## Repo map
- `frontend/`: React 18 + TypeScript + Vite + Zustand. `src/api.ts` (calls), `src/store.ts` (state), `src/components/`. Vitest tests.
- `api/src/ItgHub.Domain`: entities (`Ticket`, `AuditLog`), enums, `Roles`.
- `api/src/ItgHub.Application`: `TicketService` (all business rules), interfaces `ITicketRepository`, `IAuditLogRepository`, `IAiClient`.
- `api/src/ItgHub.Infrastructure`: EF Core `AppDbContext`, repositories, `HttpAiClient`, DI setup.
- `api/src/ItgHub.Api`: `Program.cs` (endpoints, auth, policies), `Auth.cs` (dev auth handler, role claims).
- `api/tests/ItgHub.Tests`: xUnit tests using in-memory fakes.
- `ai-service/`: `app/main.py` (endpoints), `providers.py` (Mock + Gemini), `retrieval.py` (keyword search over `kb/`), `prompts/*.vN.txt`.
- `docs/`: AI_USAGE.md, adr/, backlog.md, deployment.md, learning-log.md.
- `docker-compose.yml` (multi-container local), root `Dockerfile` + `deploy/start.sh` + `render.yaml` (single-container free demo), `.env.example`, `.github/workflows/{ci,deploy}.yml`.
- `api/src/ItgHub.Api/DemoData.cs`: sample tickets seeded when `APP_MODE=demo`.

## API (all under /api, auth required)
GET /me · GET /tickets?status&page&pageSize · GET /tickets/{id} · POST /tickets · PATCH /tickets/{id}/status (Agent/Admin) · POST /chat · GET /audit (Admin). Public: GET /health. Swagger at /swagger.

## Key rules and conventions
- Business rules live in `TicketService`, never in endpoints or repositories.
- Requesters see only their own tickets; staff see all; only staff change status; every create/status change writes an audit entry.
- AI must never block ticket creation: failures return null/fallback.
- Prompts are versioned files (`triage.v1.txt`); AI output is validated with pydantic; user text is treated as data.
- `APP_MODE`: `cloud` (default, real Google sign-in) | `local` (laptop) | `demo` (public demo, fake data only). local/demo use demo headers X-Demo-User / X-Demo-Role. `AI_PROVIDER=mock|gemini`; the public demo uses Gemini via a free AI Studio key (`GEMINI_API_KEY`, `GEMINI_MODEL`, `AI_DAILY_LIMIT` default 150/day) and falls back to the mock on any error or when the limit is hit (`ResilientProvider` in `providers.py`). Chat replies carry `provider` (`gemini`/`mock`), shown in the UI.
- AI-generated code must be read, tested and reviewed (docs/AI_USAGE.md).
- Decisions are recorded as ADRs in `docs/adr/` (0001 separate services, 0002 EnsureCreated now/migrations later, 0003 mock+real behind interfaces, 0004 free single-container demo).

## Current status (honest)
- Verified by running: Python AI service (6 pytest tests pass); frontend incl. demo banner (type-check, production build and 3 Vitest tests pass).
- Written but NEVER compiled or run: the whole .NET API (including demo mode, sample data, rate limiter, static-file serving) and its 8 xUnit tests (no .NET SDK was available where it was written). Expect small compile or runtime fixes on first `dotnet test` / `docker compose up`.
- Written but untested against real services: Vertex AI mode (Gemini API-key mode is unit-tested with a fake client; first live test pending), Google JWT validation, GitHub Actions workflows, all Docker images (incl. the single-container demo image), Docker Compose, render.yaml.
- Not built: Node worker, Pub/Sub, Firestore, IAP, Workspace integration, client SDK, Playwright, EF migrations, Google sign-in button, learning-log content.

## Suggested next steps
1. Run `docker compose up --build` and `dotnet test`; fix whatever fails first. Then build the root image (`docker build -t itg-demo .`) to test the demo container.
1b. Deploy the free demo (docs/deployment.md section A) and add the live address to the README.
2. Add EF Core migrations and Google sign-in in the UI.
3. Node worker + Pub/Sub + Firestore chat history (Sprint 4).
4. Playwright end-to-end tests, then deploy to Cloud Run.

## How Claude should help on this project
- Explain simply first, details second. Define jargon the first time.
- Before claiming something works, say whether it was actually run.
- Keep changes small and update the README status icons and docs/backlog.md when something changes.
