from fastapi.testclient import TestClient

from app.main import app

client = TestClient(app)


def test_health():
    body = client.get("/health").json()
    assert body["status"] == "ok" and body["documents"] >= 4


def test_triage_access_request():
    r = client.post("/triage", json={"title": "Need access to payroll", "description": "My account has no permission"})
    assert r.status_code == 200
    assert r.json()["category"] == "access"
    assert r.json()["suggested_team"] == "Security"


def test_triage_critical_when_everyone_is_affected():
    r = client.post("/triage", json={"title": "Email is down", "description": "Everyone in the company has an error"})
    assert r.json()["priority"] == "critical"
    assert r.json()["category"] == "incident"


def test_triage_rejects_empty_title():
    assert client.post("/triage", json={"title": "", "description": "x"}).status_code == 422


def test_chat_answers_from_knowledge_base():
    r = client.post("/chat", json={"message": "How do I reset my VPN?"})
    body = r.json()
    assert "Sign out" in body["answer"]
    assert body["sources"][0]["file"] == "vpn-reset.md"


def test_chat_admits_when_it_does_not_know():
    body = client.post("/chat", json={"message": "What is the meaning of life"}).json()
    assert body["sources"] == []
    assert "ticket" in body["answer"].lower()


# ---------- Gemini provider, tested with a fake client (no key, no internet) ----------
from app.providers import DailyBudget, GeminiProvider, MockProvider, ResilientProvider
from app.retrieval import KnowledgeBase
from app.schemas import TriageRequest


class _FakeResponse:
    def __init__(self, text): self.text = text


class _FakeModels:
    def __init__(self, text=None, error=None): self.text, self.error, self.calls = text, error, 0

    def generate_content(self, **kwargs):
        self.calls += 1
        if self.error:
            raise self.error
        return _FakeResponse(self.text)


class _FakeClient:
    def __init__(self, text=None, error=None): self.models = _FakeModels(text, error)


_KB = KnowledgeBase("kb")
_JSON = '{"category":"access","priority":"high","summary":"Cannot log in.","suggested_team":"Security"}'


def test_gemini_triage_parses_json():
    p = GeminiProvider(client=_FakeClient(text="```json\n" + _JSON + "\n```"))
    assert p.triage(TriageRequest(title="Login", description="locked")).category == "access"


def test_gemini_chat_marks_provider():
    p = GeminiProvider(client=_FakeClient(text="Sign out and back in."))
    r = p.chat("How do I reset my VPN?", _KB)
    assert r.provider == "gemini" and r.sources


def test_falls_back_to_mock_when_gemini_errors():
    p = ResilientProvider(GeminiProvider(client=_FakeClient(error=RuntimeError("quota"))), DailyBudget(10))
    assert p.chat("How do I reset my VPN?", _KB).provider == "mock"
    assert p.triage(TriageRequest(title="Email is down", description="everyone")).priority == "critical"


def test_falls_back_when_gemini_returns_garbage():
    p = ResilientProvider(GeminiProvider(client=_FakeClient(text="not json")), DailyBudget(10))
    assert p.triage(TriageRequest(title="Need access", description="permission")).category == "access"


def test_daily_budget_stops_calls_to_gemini():
    client = _FakeClient(text="ok")
    p = ResilientProvider(GeminiProvider(client=client), DailyBudget(1))
    p.chat("How do I reset my VPN?", _KB)
    assert p.chat("How do I reset my VPN?", _KB).provider == "mock"
    assert client.models.calls == 1


def test_no_match_is_labelled_none_and_does_not_use_budget_or_gemini():
    client = _FakeClient(text="should not be used")
    budget = DailyBudget(1)
    p = ResilientProvider(GeminiProvider(client=client), budget)
    r = p.chat("What is the weather?", _KB)
    assert r.provider == "none" and r.sources == []
    assert client.models.calls == 0
    assert budget.try_take()  # the one daily call is still available


def test_sources_list_only_the_best_matching_article():
    r = GeminiProvider(client=_FakeClient(text="Usually within 2 working days.")).chat(
        "How long does access approval take?", _KB)
    assert [s.file for s in r.sources] == ["request-access.md"]
    assert [s.file for s in MockProvider().chat("How do I reset my VPN?", _KB).sources] == ["vpn-reset.md"]
