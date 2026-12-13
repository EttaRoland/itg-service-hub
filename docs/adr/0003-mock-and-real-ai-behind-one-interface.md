# ADR 0003: Mock and real AI behind one interface; secure-by-default auth mode
**Decision:** `AI_PROVIDER=mock|gemini` and `APP_MODE=local|cloud` select implementations at startup. `APP_MODE` defaults to `cloud` so a forgotten setting never exposes the demo sign-in.
**Why:** Build and test without a Google Cloud project; deploy by changing settings only.
**Trade-off:** The mock is simple keyword logic, so local triage is less smart than Gemini.
