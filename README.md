# ITG Service Hub

**🌐 Live demo: https://itg-service-hub.onrender.com** · **💻 Code: https://github.com/EttaRoland/itg-service-hub**

An internal portal where staff submit and track IT and business requests, with an **AI assistant** that answers questions and **automatically triages** new tickets (suggests category, priority, summary and team).

It is built as small services so other teams can reuse the parts they need.

> **Status key:** ✅ built and tested · 🧪 written, not yet fully tested

---

## Screenshots

![ITG Service Hub dashboard](docs/screenshots/05-dashboard.png)
**The dashboard**: create a ticket on the left, ask the assistant on the right. The "Viewing as" menu switches between Requester, Agent and Admin.

| | |
|---|---|
| ![Ticket list](docs/screenshots/01-ticket-list.png)<br>**My tickets with AI triage**: each ticket shows the category, priority and suggested team from the AI; a requester sees only their own | ![AI assistant](docs/screenshots/02-assistant.png)<br>**Ask the assistant**: answers from the knowledge base and names its source |
| ![Agent view](docs/screenshots/03-agent-view.png)<br>**Agent view**: sees everyone's tickets and changes their status | ![Audit log](docs/screenshots/04-audit-log.png)<br>**Admin view**: audit log of who did what |

---

## 1. Try it

### Online (nothing to install)

Open **https://itg-service-hub.onrender.com** and follow the steps in the list below. The demo holds only sample data, so do not enter real information.

### On your computer (optional)

You need Git and Docker Desktop.

```bash
git clone https://github.com/EttaRoland/itg-service-hub.git
cd itg-service-hub
cp .env.example .env
docker compose up --build
```

Open **http://localhost:3000** (or the live link above) and try this:

1. Create a ticket: *"Email is down"*, details: *"Everyone in the company has an error"*. The AI marks it **Critical**, category **incident**.
2. In the **Ask the assistant** box, type *"How do I reset my VPN?"*. It answers from the knowledge base and names its source.
3. Top right, switch **Viewing as** to **Agent**: you now see everyone's tickets and can change their status.
4. Switch to **Admin**: an **Audit log** appears showing who did what.

API documentation (Swagger, local only): **http://localhost:5000/swagger**

### What you can ask the assistant

The assistant answers **only from its knowledge base** (the files in `ai-service/kb/`). It covers four topics. Any of these questions work, and rewording them works too:

| Topic | Example questions |
|---|---|
| Reset your VPN | *How do I reset my VPN?* · *My VPN is not working* |
| Reset your password | *How do I reset my password?* · *I forgot my password* · *How many wrong attempts lock my account?* |
| Request access to a system | *How do I request access to a system?* · *How long does access approval take?* |
| Request a new laptop or equipment | *How do I request a new laptop?* · *My laptop is broken* · *I need new equipment* |

If a question is not covered (for example *"What is the weather?"*), the assistant says it could not find an answer in the knowledge base and suggests creating a ticket. This is on purpose: it does not invent answers. Under each reply you can see which articles it used and whether **Gemini** or the **custom built-in AI** wrote the answer.

### Ticket ideas for the AI triage

Create tickets with different wording and watch the category, priority and team change, for example *"Email is down / everyone is affected"*, *"Need access to the finance system"*, or *"My laptop screen is cracked"*.

---

## 2. How the pieces fit together

```
  Browser (React)
       │
       ▼
  .NET API ───────────►  PostgreSQL   (tickets, audit log)
       │
       ▼
  Python AI service ──►  Gemini   (or the built-in mock)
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
| .NET, Python, React, SOLID | .NET API in four layers (Domain, Application, Infrastructure, Api); business rules in `TicketService`; Python for AI; React for UI. | 🧪 .NET · ✅ Python/React |
| APIs and reusable components for other teams | Documented REST API with Swagger/OpenAPI. | 🧪 |
| SQL, ORM, query optimisation | PostgreSQL via Entity Framework Core, indexes matching real queries, paged lists, `AsNoTracking` reads. | 🧪 |
| Responsive, accessible UI, state management | React components, labelled forms, keyboard focus, skip link, `aria-live` chat, dark mode, mobile layout, Zustand store. | ✅ |

### 2. AI-assisted development
| Requirement | How | Status |
|---|---|---|
| Chatbot, content analysis | Chatbot searches the knowledge base then answers only from it (RAG). Triage analyses each ticket into validated JSON. | ✅ mock · ✅ Gemini (running on the live demo; falls back to the mock if the free quota is used up or Gemini fails) |
| AI coding tools used safely | Rules in `docs/AI_USAGE.md` and the PR checklist. | ✅ |
| Prompt engineering | Versioned prompt files in `ai-service/prompts/`; the model is told to treat user text as data. | ✅ |

### 3. Access control and DevOps
| Requirement | How | Status |
|---|---|---|
| Roles and access control (RBAC) | Three roles (Requester, Agent, Admin) enforced by policies. The demo uses simulated sign-in with a role switcher. | 🧪 |
| Work with infrastructure team | `docs/deployment.md` lists every setting. | ✅ |
| CI/CD | GitHub Actions runs the tests on every push; Render redeploys the live demo automatically after each push to GitHub. | ✅ deploy · 🧪 tests |

### 4. Quality and process
| Requirement | How | Status |
|---|---|---|
| Unit and integration tests | Python: 13 tests ✅. React: 3 tests ✅. .NET: 8 tests 🧪. | mixed |
| Scrum, code review | `docs/backlog.md` and `.github/pull_request_template.md`. | ✅ |
| Documentation | This README, Swagger, ADRs, deployment notes. | ✅ |

### 5. Collaboration and growth
| Requirement | How | Status |
|---|---|---|
| Shared components, consistent practices | One layered structure, one API for all consumers. | 🧪 |
| Technical discussions, trade-offs | Architecture Decision Records in `docs/adr/`. | ✅ |

---

## 4. Settings that switch the app's behaviour

| Setting | Values |
|---|---|
| `APP_MODE` | `local`: simulated sign-in with a role switcher, for your computer. `demo`: the same, plus sample data, for the public demo (sample data only, never real information). |
| `AI_PROVIDER` | `mock`: built-in mock AI, no key needed. `gemini`: real Gemini, needs a free `GEMINI_API_KEY` (see `docs/deployment.md`). |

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
4. For real Gemini answers, get a free key at aistudio.google.com and add `GEMINI_API_KEY` (and, if the service was not created from the Blueprint, `AI_PROVIDER=gemini` and `GEMINI_MODEL`) under the service's **Environment** tab. See `docs/deployment.md`.
5. Put the resulting web address at the top of this README.

The demo uses `APP_MODE=demo` (sample data, simulated sign-in, real Gemini on Google's free tier with automatic fallback to a built-in mock, rate-limited).
