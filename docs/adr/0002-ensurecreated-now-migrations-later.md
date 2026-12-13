# ADR 0002: Create the database with EnsureCreated for now
**Decision:** The API calls `EnsureCreated()` at startup.
**Why:** Fastest way to a running demo.
**Trade-off:** It cannot evolve an existing schema. Before real production data, switch to EF Core migrations (`dotnet ef migrations add`).
