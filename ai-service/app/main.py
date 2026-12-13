from fastapi import FastAPI, HTTPException

from .config import settings
from .providers import get_provider
from .retrieval import KnowledgeBase
from .schemas import ChatRequest, ChatResponse, TriageRequest, TriageResult

app = FastAPI(title="ITG AI Service", version="1.0.0")
provider = get_provider()
kb = KnowledgeBase(settings.kb_dir)


@app.get("/health")
def health() -> dict:
    return {"status": "ok", "provider": settings.ai_provider, "documents": len(kb.docs)}


@app.post("/triage", response_model=TriageResult)
def triage(req: TriageRequest) -> TriageResult:
    try:
        return provider.triage(req)
    except Exception as exc:  # AI failures must never break ticket creation
        raise HTTPException(status_code=502, detail=f"AI triage failed: {exc}") from exc


@app.post("/chat", response_model=ChatResponse)
def chat(req: ChatRequest) -> ChatResponse:
    try:
        return provider.chat(req.message, kb)
    except Exception as exc:
        raise HTTPException(status_code=502, detail=f"AI chat failed: {exc}") from exc
