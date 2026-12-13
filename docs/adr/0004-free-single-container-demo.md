# ADR 0004: Free single-container public demo on Render + Neon
**Decision:** The public demo runs as one container (web + API + mock AI) on Render's free plan with a Neon free database, in `APP_MODE=demo`.
**Why:** The owner cannot spend money or provide a card for a portfolio demo. One container means one wake-up delay instead of a chain of sleeping services, and the free host's 750 shared hours are not split.
**Trade-offs:** The demo is not on Google Cloud (the cloud setup stays in the repo, documented but not live). Free services sleep, so the first visit is slow. Demo sign-in is simulated, so only fake data is allowed and the AI is the mock.
