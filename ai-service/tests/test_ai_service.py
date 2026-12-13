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
