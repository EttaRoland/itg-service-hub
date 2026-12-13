#!/bin/sh
# Starts the AI service (internal only) and the .NET API, which also serves the web app.
set -e
cd /ai
/venv/bin/uvicorn app.main:app --host 127.0.0.1 --port 8000 &
cd /app
export ASPNETCORE_URLS="http://0.0.0.0:${PORT:-8080}"
exec dotnet ItgHub.Api.dll
