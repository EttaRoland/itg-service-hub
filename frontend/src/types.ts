export type Role = "Requester" | "Agent" | "Admin";
export type Status = "Open" | "InProgress" | "Resolved" | "Closed";
export type Priority = "Low" | "Medium" | "High" | "Critical";

export interface Ticket {
  id: string;
  title: string;
  description: string;
  requesterEmail: string;
  status: Status;
  category: string;
  priority: Priority;
  aiSummary?: string | null;
  suggestedTeam?: string | null;
  triagedByAi: boolean;
  createdAtUtc: string;
}

export interface ChatSource { title: string; file: string }
export interface ChatAnswer { answer: string; sources: ChatSource[]; provider?: string }
export interface AuditEntry { id: string; atUtc: string; actor: string; action: string; ticketId?: string; details: string }
export interface Session { email: string; role: Role }
