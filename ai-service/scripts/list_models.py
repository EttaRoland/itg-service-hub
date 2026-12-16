"""Prints the Gemini models your API key can use. Run from the ai-service folder:
    GEMINI_API_KEY=your-key python scripts/list_models.py
Copy a name such as gemini-flash-lite-latest into the GEMINI_MODEL setting."""
import os

from google import genai

client = genai.Client(api_key=os.environ["GEMINI_API_KEY"])
for m in client.models.list():
    if "generateContent" in (m.supported_actions or []):
        print(m.name.removeprefix("models/"))
