"""AI providers behind one interface, so local mode and cloud mode are interchangeable."""
import json
import logging
import re
import threading
from datetime import datetime, timezone
from typing import Protocol

from .config import settings
from .prompts import load_prompt
from .retrieval import KnowledgeBase
from .schemas import ChatResponse, Source, TriageRequest, TriageResult

log = logging.getLogger("itg.ai")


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
                sources=[], provider="none")  # "none": no AI wrote this, nothing matched
        best = kb.best_matches(message)
        return ChatResponse(answer=best[0].text.strip(),
                            sources=[Source(title=d.title, file=d.file) for d in best])


# ---------- Gemini provider: Gemini API key (free, local/demo) or Vertex AI (cloud) ----
class DailyBudget:
    """Counts Gemini calls per UTC day so a public demo can never exhaust the free quota."""

    def __init__(self, limit: int) -> None:
        self.limit, self._day, self._used = limit, "", 0
        self._lock = threading.Lock()

    def try_take(self) -> bool:
        today = datetime.now(timezone.utc).strftime("%Y-%m-%d")
        with self._lock:
            if today != self._day:
                self._day, self._used = today, 0
            if self._used >= self.limit:
                return False
            self._used += 1
            return True


class GeminiProvider:
    def __init__(self, client=None) -> None:
        if client is not None:  # tests pass a fake client
            self.client = client
            return
        from google import genai  # imported here so mock mode needs no Google packages
        from google.genai import types

        options = types.HttpOptions(timeout=settings.ai_timeout_seconds * 1000)
        if settings.gcp_project:
            self.client = genai.Client(vertexai=True, project=settings.gcp_project,
                                       location=settings.gcp_location, http_options=options)
        else:
            self.client = genai.Client(api_key=settings.gemini_api_key, http_options=options)

    def _ask(self, prompt: str, as_json: bool = False) -> str:
        config = {"temperature": 0.0 if as_json else 0.2}
        if as_json:
            config["response_mime_type"] = "application/json"
        response = self.client.models.generate_content(
            model=settings.gemini_model, contents=prompt, config=config)
        return response.text or ""

    def triage(self, req: TriageRequest) -> TriageResult:
        raw = self._ask(load_prompt("triage.v1.txt", title=req.title, description=req.description), as_json=True)
        match = re.search(r"\{.*\}", raw, re.S)
        # Validation: if the model returns something unexpected, pydantic raises and the caller falls back.
        return TriageResult(**json.loads(match.group(0) if match else raw))

    def chat(self, message: str, kb: KnowledgeBase) -> ChatResponse:
        docs = kb.search(message, limit=3)
        if not docs:  # nothing relevant to ground on: do not ask the model, do not spend quota
            return MockProvider().chat(message, kb)
        context = "\n\n".join(f"[{d.file}]\n{d.text}" for d in docs)
        answer = self._ask(load_prompt("chat.v1.txt", context=context, question=message))
        return ChatResponse(answer=answer.strip(), provider="gemini",
                            sources=[Source(title=d.title, file=d.file) for d in kb.best_matches(message)])


class ResilientProvider:
    """Gemini first; the mock whenever Gemini fails, times out, returns bad JSON or the daily budget is used.

    The app therefore never shows an error just because the free AI quota ran out."""

    def __init__(self, primary: AiProvider, budget: DailyBudget) -> None:
        self.primary, self.budget, self.fallback = primary, budget, MockProvider()

    def triage(self, req: TriageRequest) -> TriageResult:
        if self.budget.try_take():
            try:
                return self.primary.triage(req)
            except Exception as exc:
                log.warning("Gemini triage failed, using mock: %s", exc)
        return self.fallback.triage(req)

    def chat(self, message: str, kb: KnowledgeBase) -> ChatResponse:
        if not kb.search(message, limit=1):  # nothing to answer from: no Gemini call, so no budget used
            return self.fallback.chat(message, kb)
        if self.budget.try_take():
            try:
                return self.primary.chat(message, kb)
            except Exception as exc:
                log.warning("Gemini chat failed, using mock: %s", exc)
        return self.fallback.chat(message, kb)


def get_provider() -> AiProvider:
    if settings.ai_provider == "gemini":
        return ResilientProvider(GeminiProvider(), DailyBudget(settings.ai_daily_limit))
    return MockProvider()
