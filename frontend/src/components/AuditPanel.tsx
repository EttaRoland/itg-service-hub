import type { AuditEntry } from "../types";

export function AuditPanel({ entries }: { entries: AuditEntry[] }) {
  return (
    <section aria-labelledby="audit-h" className="card">
      <h2 id="audit-h">Audit log</h2>
      {entries.length === 0 ? (
        <p className="empty">Nothing recorded yet.</p>
      ) : (
        <div className="scroll">
          <table>
            <thead><tr><th>When</th><th>Who</th><th>What</th><th>Details</th></tr></thead>
            <tbody>
              {entries.map((a) => (
                <tr key={a.id}>
                  <td>{new Date(a.atUtc).toLocaleString()}</td>
                  <td>{a.actor}</td>
                  <td>{a.action}</td>
                  <td>{a.details}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
