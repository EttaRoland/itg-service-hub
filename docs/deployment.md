# Deployment notes

## A. Free public demo (for reviewers and employers): Render + Neon, no card needed

Everything runs in one container built from the root `Dockerfile`: React app + .NET API + mock AI service. Data lives in a Neon Postgres database. `render.yaml` describes the service.

**Steps**
1. **GitHub:** create a repository and push this folder to it.
2. **Neon** (neon.com): sign up, create a project, copy the **connection string** (it starts with `postgresql://`). The API converts that format automatically.
3. **Render** (render.com): sign up with your GitHub account. Choose **New → Blueprint**, select the repository. When asked for `ConnectionStrings__Default`, paste the Neon string. Click **Apply**. The first build takes several minutes.
4. **Open the address Render shows** (`https://itg-service-hub-xxxx.onrender.com`). You should see the app with a "Demo" banner and six sample tickets.
5. Put the address at the top of `README.md`.

**Things to know**
- Free Render services sleep after 15 minutes without visitors, and waking takes about a minute. Tell reviewers in the README. Neon's free database also sleeps when idle and wakes in a few seconds.
- Render gives 750 free hours per month shared by all free services in your workspace. One service running all month fits; do not add a second free service to the same workspace.
- Optional keep-awake: a free pinger (for example cron-job.org) calling `https://<your-address>/health` every 10 minutes. This uses nearly all 750 hours, so only do it while employers may be visiting.
- Do not use Render's own free Postgres for this: it expires after 30 days.
- Demo mode has no real sign-in. Anyone can pick any role, so it must only ever contain fake data. Real Gemini is switched off (`AI_PROVIDER=mock`) so strangers cannot run up an AI bill. Requests are limited to 120 per minute per visitor.
- Free limits can change. Check render.com/docs/free and neon.com/docs/introduction/plans before relying on them.

## B. Cloud setup (Google Cloud Run): included, not live

Needs a Google Cloud billing account (a card), so it is not used for the free demo. Settings for the infrastructure team:

| Setting | Where | Purpose |
|---|---|---|
| `APP_MODE=cloud` | api | Real Google sign-in |
| `Auth__GoogleClientId` | api | OAuth client ID used to validate tokens |
| `Auth__Admins`, `Auth__Agents` | api | Comma-separated emails that get those roles |
| `ConnectionStrings__Default` | api | PostgreSQL connection string (use Secret Manager) |
| `AiService__BaseUrl` | api | URL of the ai-service service |
| `AI_PROVIDER=gemini`, `GCP_PROJECT`, `GCP_LOCATION` | ai-service | Use Vertex AI |

GitHub secrets for `.github/workflows/deploy.yml`: `GCP_PROJECT_ID`, `GCP_SA_KEY`. Enable Cloud Run, Artifact Registry and Vertex AI. The multi-service setup uses the Dockerfiles inside `api/`, `ai-service/` and `frontend/` (the frontend's `nginx.conf` must point `proxy_pass` at the API's address).
Not yet done: Identity-Aware Proxy, a Google sign-in button in the UI, Pub/Sub and the worker.
