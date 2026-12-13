"""AI providers behind one interface, so local mode and cloud mode are interchangeable."""
import json
import re
from typing import Protocol

from .config import settings
from .prompts import load_prompt
from .retrieval import KnowledgeBase
from .schemas import ChatResponse, Source, TriageRequest, TriageResult


class AiProvider(Protocol):
    def triage(self, req: TriageRequest) -> TriageResult: ...
    def chat(self, message: str, kb: KnowledgeBase) -> ChatResponse: ...


# ---------- Mock provider: no internet, no key, predictable -----------------
_CATEGORY_WORDS = {
    "access": ["access", "permission", "account", "login", "password", "locked", "role"],
    "incident": ["down", "outage", "error", "crash", "broken", "not working", "slow", "fails", "failed"],
    "change": ["change", "upgrade", "install", "deploy", "migrate", "update"],
    "hardware": ["laptop", "monitor", "keyboard", "mouse", "printer", "phone", "screen"],
}
_TEAMS = {"access": "Security", "incident": "Infrastructure", "change": "Applications",
          "hardware": "Service Desk", "other": "Service Desk"}


class MockProvider:
    def triage(self, req: TriageRequest) -> TriageResult:
        text = f"{req.title} {req.description}".lower()
        category = "other"
        best = 0
        for name, words in _CATEGORY_WORDS.items():
            hits = sum(1 for w in words if w in text)
            if hits > best:
                category, best = name, hits
        if any(w in text for w in ["everyone", "all users", "whole company", "data loss", "production down"]):
            priority = "critical"
        elif any(w in text for w in ["urgent", "asap", "cannot work", "can't work", "blocked", "down"]):
            priority = "high"
        elif category == "incident":
            priority = "medium"
        else:
            priority = "low"
        summary = (req.title.strip() + ". " + req.description.strip())[:140].strip()
        return TriageResult(category=category, priority=priority, summary=summary,
                            suggested_team=_TEAMS[category])

    def chat(self, message: str, kb: KnowledgeBase) -> ChatResponse:
        docs = kb.search(message)
        if not docs:
            return ChatResponse(
                answer="I could not find that in the knowledge base. Please create a ticket and an agent will help.",
                sources=[])
        best = docs[0]
        return ChatResponse(answer=best.text.strip(),
                            sources=[Source(title=d.title, file=d.file) for d in docs])


# ---------- Gemini provider: Gemini API key (local) or Vertex AI (cloud) ----
class GeminiProvider:
    def __init__(self) -> None:
        from google import genai  # imported here so mock mode needs no Google packages

        if settings.gcp_project:
            self.client = genai.Client(vertexai=True, project=settings.gcp_project,
                                       location=settings.gcp_location)
        else:
            self.client = genai.Client(api_key=settings.gemini_api_key)

    def _ask(self, prompt: str) -> str:
        return self.client.models.generate_content(model=settings.gemini_model, contents=prompt).text or ""

    def triage(self, req: TriageRequest) -> TriageResult:
        raw = self._ask(load_prompt("triage.v1.txt", title=req.title, description=req.description))
        match = re.search(r"\{.*\}", raw, re.S)
        # Validation: if the model returns something unexpected, pydantic raises and the API falls back.
        return TriageResult(**json.loads(match.group(0) if match else raw))

    def chat(self, message: str, kb: KnowledgeBase) -> ChatResponse:
        docs = kb.search(message, limit=3)
        if not docs:
            return MockProvider().chat(message, kb)
        context = "\n\n".join(f"[{d.file}]\n{d.text}" for d in docs)
        answer = self._ask(load_prompt("chat.v1.txt", context=context, question=message))
        return ChatResponse(answer=answer.strip(), sources=[Source(title=d.title, file=d.file) for d in docs])


def get_provider() -> AiProvider:
    return GeminiProvider() if settings.ai_provider == "gemini" else MockProvider()
