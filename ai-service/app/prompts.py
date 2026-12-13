"""Prompts live in versioned text files (prompts/*.vN.txt), not inside code."""
from pathlib import Path

from .config import settings


def load_prompt(name: str, **values: str) -> str:
    text = (Path(settings.prompts_dir) / name).read_text(encoding="utf-8")
    for key, value in values.items():
        text = text.replace("{{" + key + "}}", value)
    return text
