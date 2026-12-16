from typing import Literal

from pydantic import BaseModel, Field

Category = Literal["access", "incident", "change", "hardware", "other"]
Priority = Literal["low", "medium", "high", "critical"]


class TriageRequest(BaseModel):
    title: str = Field(min_length=1, max_length=200)
    description: str = Field(default="", max_length=4000)


class TriageResult(BaseModel):
    category: Category
    priority: Priority
    summary: str
    suggested_team: str


class ChatRequest(BaseModel):
    message: str = Field(min_length=1, max_length=2000)


class Source(BaseModel):
    title: str
    file: str


class ChatResponse(BaseModel):
    answer: str
    sources: list[Source]
    provider: str = "mock"  # "gemini", "mock" or "none" (no match found): lets the UI show who answered
