# ADR 0001: Separate services per language
**Decision:** .NET API (core), Python service (AI), React frontend, each in its own container.
**Why:** Each language is used where it is strongest (Python for AI libraries, .NET for the main business API). Teams can consume the API without touching AI code.
**Trade-off:** More moving parts than one app. Docker Compose keeps local setup to one command.
