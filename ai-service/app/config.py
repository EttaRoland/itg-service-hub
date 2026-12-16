"""Settings read from environment variables (see .env.example)."""
from pydantic_settings import BaseSettings


class Settings(BaseSettings):
    # "mock" = no external AI needed. "gemini" = real Gemini (API key or Vertex AI).
    ai_provider: str = "mock"
    gemini_api_key: str = ""
    gemini_model: str = "gemini-flash-lite-latest"  # check yours with scripts/list_models.py
    # Set both to use Vertex AI (cloud mode) instead of an API key.
    gcp_project: str = ""
    gcp_location: str = "us-central1"
    # Free-tier protection: after this many Gemini calls per day (UTC) the service answers with the mock.
    ai_daily_limit: int = 150
    ai_timeout_seconds: int = 15
    kb_dir: str = "kb"
    prompts_dir: str = "prompts"


settings = Settings()
