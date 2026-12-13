import type { Status, Ticket } from "../types";

const statuses: Status[] = ["Open", "InProgress", "Resolved", "Closed"];

interface Props {
  tickets: Ticket[];
  loading: boolean;
  canEdit: boolean;
  onStatus: (id: string, status: Status) => void;
}

export function TicketList({ tickets, loading, canEdit, onStatus }: Props) {
  if (loading && tickets.length === 0) return <p>Loading requests…</p>;
  if (tickets.length === 0) return <p className="empty">No requests yet. Create your first ticket above.</p>;

  return (
    <ul className="tickets" aria-label="Requests">
      {tickets.map((t) => (
        <li key={t.id} className={`ticket p-${t.priority.toLowerCase()}`}>
          <div className="row">
            <h3>{t.title}</h3>
            <span className="badge">{t.priority}</span>
          </div>
          <p className="meta">
            {t.category} · {t.requesterEmail} · {new Date(t.createdAtUtc).toLocaleString()}
          </p>
          {t.triagedByAi && t.aiSummary && (
            <p className="triage">
              AI triage: {t.aiSummary} Suggested team: <strong>{t.suggestedTeam}</strong>.
            </p>
          )}
          {canEdit ? (
            <label className="status">
              Status
              <select value={t.status} onChange={(e) => onStatus(t.id, e.target.value as Status)}>
                {statuses.map((s) => <option key={s}>{s}</option>)}
              </select>
            </label>
          ) : (
            <p className="status-text">Status: {t.status}</p>
          )}
        </li>
      ))}
    </ul>
  );
}
