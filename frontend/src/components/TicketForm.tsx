import { useState, type FormEvent } from "react";

interface Props {
  onCreate: (title: string, description: string) => Promise<void>;
}

export function TicketForm({ onCreate }: Props) {
  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await onCreate(title.trim(), description.trim());
      setTitle("");
      setDescription("");
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className="card form" onSubmit={submit}>
      <label htmlFor="title">What do you need?</label>
      <input id="title" value={title} maxLength={200} onChange={(e) => setTitle(e.target.value)}
             placeholder="e.g. I cannot sign in to the VPN" />
      <label htmlFor="desc">Details (optional)</label>
      <textarea id="desc" rows={3} value={description} onChange={(e) => setDescription(e.target.value)} />
      {error && <p role="alert" className="error">{error}</p>}
      <button type="submit" disabled={busy || title.trim().length === 0}>
        {busy ? "Creating…" : "Create ticket"}
      </button>
    </form>
  );
}
