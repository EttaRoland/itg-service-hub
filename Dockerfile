# ONE container that runs the whole app (web + API + AI service). Used for the free public demo.
# For the normal multi-container setup use docker-compose.yml instead.
FROM node:22-alpine AS web
WORKDIR /web
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ .
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS api
WORKDIR /src
COPY api/src/ src/
RUN dotnet publish src/ItgHub.Api/ItgHub.Api.csproj -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:8.0
RUN apt-get update && apt-get install -y --no-install-recommends python3 python3-venv \
    && rm -rf /var/lib/apt/lists/*
RUN python3 -m venv /venv && /venv/bin/pip install --no-cache-dir \
    fastapi==0.115.6 "uvicorn[standard]==0.34.0" pydantic==2.10.4 pydantic-settings==2.7.1 google-genai==3.10.0
WORKDIR /app
COPY --from=api /out .
COPY --from=web /web/dist ./wwwroot
COPY ai-service/app /ai/app
COPY ai-service/prompts /ai/prompts
COPY ai-service/kb /ai/kb
COPY deploy/start.sh /start.sh
RUN sed -i 's/\r$//' /start.sh
ENV AI_PROVIDER=mock \
    AiService__BaseUrl=http://127.0.0.1:8000
CMD ["sh", "/start.sh"]
