# ITG Service Hub

An internal portal where staff submit and track IT and business requests, with an **AI assistant** that answers questions and **automatically triages** new tickets (suggests category, priority, summary and team).

It is built as small services so other teams can reuse the parts they need.

> **Status key:** ✅ built and tested · 🧪 written, not yet run (the .NET code could not be compiled where it was written, so run its tests first) · 🔲 not built yet

---

## 1. Try it in 3 minutes

You need Git and Docker Desktop.

```bash
git clone https://github.com/<your-username>/itg-service-hub.git
cd itg-service-hub
cp .env.example .env
docker compose up --build
```

Open **http://localhost:3000** and try this:

1. Create a ticket: *"Email is down"*, details: *"Everyone in the company has an error"*. The AI marks it **Critical**, category **incident**.
2. In the **Ask the assistant** box, type *"How do I reset my VPN?"*. It answers from the knowledge base and names its source.
3. Top right, switch **Viewing as** to **Agent**: you now see everyone's tickets and can change their status.
4. Switch to **Admin**: an **Audit log** appears showing who did what.

API documentation (Swagger): **http://localhost:5000/swagger**

---

## 2. How the pieces fit together

```
  Browser (React)
       │
       ▼
  .NET API ───────────►  PostgreSQL   (tickets, audit log)
       │
       ▼
  Python AI service ──►  Gemini / Vertex AI   (or the built-in mock)
```

```
itg-service-hub/
├── frontend/       React + TypeScript interface
├── api/            .NET main API: Domain / Application / Infrastructure / Api + tests
├── ai-service/     Python FastAPI: triage + chatbot, prompts/, kb/ (knowledge base)
├── docs/           AI_USAGE.md, ADRs, backlog, deployment notes
├── docker-compose.yml     runs everything locally
└── .github/        CI tests, deploy pipeline, PR template
```

---

## 3. How each job requirement is implemented

### 1. Core development
| Requirement | How | Status |
|---|---|---|
| .NET, Node, Python, React, SOLID | .NET API in four layers (Domain, Application, Infrastructure, Api); business rules in `TicketService`; Python for AI; React for UI. A Node worker is planned. | 🧪 .NET · ✅ Python/React · 🔲 Node |
| APIs and reusable components for other teams | Documented REST API with Swagger/OpenAPI. A client SDK is planned. | 🧪 API · 🔲 SDK |
| SQL and NoSQL, ORM, query optimisation | PostgreSQL via Entity Framework Core, indexes matching real queries, paged lists, `AsNoTracking` reads. Firestore for chat history is planned. | 🧪 SQL · 🔲 NoSQL |
| Responsive, accessible UI, state management | React components, labelled forms, keyboard focus, skip link, `aria-live` chat, dark mode, mobile layout, Zustand store. | ✅ |

### 2. AI-assisted development
| Requirement | How | Status |
|---|---|---|
| Chatbot, content analysis | Chatbot searches the knowledge base then answers only from it (RAG). Triage analyses each ticket into validated JSON. | ✅ mock · 🧪 Gemini (live demo; falls back to mock if the free quota is used) |
| AI coding tools used safely | Rules in `docs/AI_USAGE.md` and the PR checklist. | ✅ |
| Prompt engineering | Versioned prompt files in `ai-service/prompts/`; the model is told to treat user text as data. | ✅ |

### 3. Cloud, integration and DevOps
| Requirement | How | Status |
|---|---|---|
| Google Cloud (Vertex AI, IAP, Workspace, storage) | Vertex AI provider written (`GCP_PROJECT` setting). IAP, Workspace and Cloud Storage are not built yet. | 🧪 Vertex AI · 🔲 rest |
| OAuth, tokens, RBAC | Three roles (Requester, Agent, Admin) enforced by policies. Cloud mode validates Google tokens; local mode uses demo sign-in. | 🧪 |
| Work with infrastructure team | `docs/deployment.md` lists every setting. | ✅ |
| Serverless, event-driven | Cloud Run deploy workflow is written; the free public demo runs on Render instead. Pub/Sub events are planned. | 🧪 Cloud Run · 🔲 events |
| CI/CD | GitHub Actions runs all tests; another workflow deploys to Cloud Run. | 🧪 |

### 4. Quality and process
| Requirement | How | Status |
|---|---|---|
| Unit and integration tests | Python: 6 tests ✅. React: 3 tests ✅. .NET: 8 tests 🧪. Playwright end-to-end: 🔲. | mixed |
| Scrum, code review | `docs/backlog.md` and `.github/pull_request_template.md`. | ✅ |
| Documentation | This README, Swagger, ADRs, deployment notes. | ✅ |

### 5. Collaboration and growth
| Requirement | How | Status |
|---|---|---|
| Shared components, consistent practices | One layered structure, one API for all consumers. | 🧪 |
| Technical discussions, trade-offs | Architecture Decision Records in `docs/adr/`. | ✅ |
| Continuous learning | `docs/learning-log.md` (you fill it in as you learn). | 🔲 |

---

## 4. Local mode vs cloud mode (the Google Cloud part, simply)

Some Google services need a real Google Cloud project, so the code has two versions of each, switched by settings only:

| Setting | `local` / `mock` (laptop) | `cloud` / `gemini` (online) |
|---|---|---|
| `APP_MODE` | `local` or `demo`: simulated sign-in with role switcher (`demo` also adds sample data) | `cloud`: real Google sign-in |
| `AI_PROVIDER` | Built-in fake AI, no key needed | Real Gemini / Vertex AI |

`local` is for your computer, and `demo` is for the public demo with fake data only. If `APP_MODE` is not set, the API assumes `cloud`.

## 5. Run the tests

```bash
cd ai-service && pip install -r requirements.txt && pytest
cd frontend && npm ci && npm test
dotnet test api/tests/ItgHub.Tests/ItgHub.Tests.csproj
```

## 6. Put it online for free (no card needed)

The public demo runs as **one container** on Render's free plan, with its database on Neon's free plan. Full click-by-click steps are in `docs/deployment.md`. In short:

1. Push this folder to a GitHub repository.
2. Create a free Neon database and copy its connection string.
3. On Render, choose **New → Blueprint**, pick your repository, paste the connection string, and deploy.
4. Put the resulting web address at the top of this README.

The demo uses `APP_MODE=demo` (sample data, simulated sign-in, real Gemini on Google's free tier with automatic fallback to a built-in mock, rate-limited). The first visit after a quiet period can take about a minute while the free host wakes up.

The cloud-ready setup (Google Cloud Run, Vertex AI, Google sign-in) is also included in the code and `docs/deployment.md` but is not running live, because it needs a paid-capable billing account.
