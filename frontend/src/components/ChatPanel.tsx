import { useState, type FormEvent } from "react";
import { api } from "../api";
import { useStore } from "../store";

interface Msg { from: "you" | "assistant"; text: string; sources?: string[]; provider?: string }

export function ChatPanel() {
  const session = useStore((s) => s.session);
  const [msgs, setMsgs] = useState<Msg[]>([
    { from: "assistant", text: "Hi! Ask me things like “How do I reset my VPN?”" },
  ]);
  const [text, setText] = useState("");
  const [busy, setBusy] = useState(false);

  async function send(e: FormEvent) {
    e.preventDefault();
    const question = text.trim();
    if (!question) return;
    setMsgs((m) => [...m, { from: "you", text: question }]);
    setText("");
    setBusy(true);
    try {
      const r = await api.chat(session, question);
      setMsgs((m) => [...m, { from: "assistant", text: r.answer, sources: r.sources.map((s) => s.title), provider: r.provider }]);
    } catch (err) {
      setMsgs((m) => [...m, { from: "assistant", text: (err as Error).message }]);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="card">
      <div className="log" role="log" aria-live="polite" aria-label="Conversation">
        {msgs.map((m, i) => (
          <div key={i} className={`msg ${m.from}`}>
            <p>{m.text}</p>
            {m.sources && m.sources.length > 0 && <small>From: {m.sources.join(", ")}</small>}
            {m.provider && <small> · {m.provider === "gemini" ? "Answered by Gemini" : m.provider === "none" ? "No matching article found" : "Answered by custom built-in AI"}</small>}
          </div>
        ))}
      </div>
      <form onSubmit={send} className="chatform">
        <label htmlFor="q" className="sr">Your question</label>
        <input id="q" value={text} onChange={(e) => setText(e.target.value)} placeholder="Type a question" />
        <button type="submit" disabled={busy || !text.trim()}>{busy ? "Thinking…" : "Ask"}</button>
      </form>
    </div>
  );
}
