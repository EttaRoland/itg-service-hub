# ADR 0004: Free single-container public demo on Render + Neon
**Decision:** The public demo runs as one container (web + API + AI service) on Render's free plan with a Neon free database, in `APP_MODE=demo`. The AI service uses Gemini through a free Google AI Studio key and falls back to the built-in mock AI if Gemini fails or the daily limit is reached.
**Why:** The owner cannot spend money or provide a card for a portfolio demo. One container means one wake-up delay instead of a chain of sleeping services, and the free host's 750 shared hours are not split.
**Trade-offs:** Free services sleep, so the first visit can be slow. Demo sign-in is simulated, so only sample data is allowed. The Gemini free tier has daily limits, which is why the fallback and a daily cap exist.
