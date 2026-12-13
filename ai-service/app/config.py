"""Settings read from environment variables (see .env.example)."""
from pydantic_settings import BaseSettings


class Settings(BaseSettings):
    # "mock" = no external AI needed. "gemini" = real Gemini (API key or Vertex AI).
    ai_provider: str = "mock"
    gemini_api_key: str = ""
    gemini_model: str = "gemini-2.0-flash"
    # Set both to use Vertex AI (cloud mode) instead of an API key.
    gcp_project: str = ""
    gcp_location: str = "us-central1"
    kb_dir: str = "kb"
    prompts_dir: str = "prompts"


settings = Settings()
