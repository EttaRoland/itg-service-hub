"""Tiny keyword search over the knowledge base (the "R" in RAG).

Simple on purpose: easy to read and test. For production, swap this class for
Vertex AI Search or embeddings without touching the rest of the service.
"""
import re
from dataclasses import dataclass
from pathlib import Path

STOP_WORDS = {
    "the", "a", "an", "to", "my", "i", "how", "do", "can", "is", "of", "and", "for", "in", "on", "it", "me",
    "what", "you", "your", "why", "when", "where", "with", "are", "be", "or", "if", "at", "by", "we", "our",
    "that", "this", "there", "have", "has", "need", "get", "from", "will", "but", "not",
}


@dataclass
class Doc:
    file: str
    title: str
    text: str


def _words(text: str) -> set[str]:
    return {w for w in re.findall(r"[a-z0-9]+", text.lower()) if w not in STOP_WORDS and len(w) > 1}


class KnowledgeBase:
    def __init__(self, directory: str):
        self.docs: list[Doc] = []
        for path in sorted(Path(directory).glob("*.md")):
            text = path.read_text(encoding="utf-8")
            first_line = text.splitlines()[0] if text else path.stem
            self.docs.append(Doc(path.name, first_line.lstrip("# ").strip(), text))

    def _scored(self, query: str) -> list[tuple[int, Doc]]:
        wanted = _words(query)
        scored = [(len(wanted & _words(d.title + " " + d.text)), d) for d in self.docs]
        scored = [s for s in scored if s[0] > 0]
        scored.sort(key=lambda s: s[0], reverse=True)
        return scored

    def search(self, query: str, limit: int = 2) -> list[Doc]:
        return [d for _, d in self._scored(query)[:limit]]

    def best_matches(self, query: str) -> list[Doc]:
        """Only the top-scoring article(s): used for the "From:" line, so it names what the answer is based on."""
        scored = self._scored(query)
        return [d for score, d in scored if score == scored[0][0]] if scored else []
