import type { AuditEntry, ChatAnswer, Session, Status, Ticket } from "./types";

// Local mode: "sign in" by sending demo headers. Cloud mode: send the Google ID token instead
// (see docs/deployment.md). The API decides which one it accepts using APP_MODE.
function headers(session: Session): HeadersInit {
  return {
    "Content-Type": "application/json",
    "X-Demo-User": session.email,
    "X-Demo-Role": session.role,
  };
}

async function request<T>(session: Session, path: string, init: RequestInit = {}): Promise<T> {
  const res = await fetch(`/api${path}`, { ...init, headers: headers(session) });
  if (!res.ok) {
    const body = await res.json().catch(() => ({}));
    throw new Error(body.error ?? `Request failed (${res.status})`);
  }
  return res.json() as Promise<T>;
}

export async function getMode(): Promise<string> {
  try {
    const res = await fetch("/api/config");
    return res.ok ? (await res.json()).mode : "";
  } catch {
    return "";
  }
}

export const api = {
  listTickets: (s: Session) => request<{ items: Ticket[]; total: number }>(s, "/tickets?pageSize=50"),
  createTicket: (s: Session, title: string, description: string) =>
    request<Ticket>(s, "/tickets", { method: "POST", body: JSON.stringify({ title, description }) }),
  setStatus: (s: Session, id: string, status: Status) =>
    request<Ticket>(s, `/tickets/${id}/status`, { method: "PATCH", body: JSON.stringify({ status }) }),
  chat: (s: Session, message: string) =>
    request<ChatAnswer>(s, "/chat", { method: "POST", body: JSON.stringify({ message }) }),
  audit: (s: Session) => request<AuditEntry[]>(s, "/audit"),
};
