import { create } from "zustand";
import { api } from "./api";
import type { AuditEntry, Role, Session, Status, Ticket } from "./types";

interface State {
  session: Session;
  tickets: Ticket[];
  audit: AuditEntry[];
  loading: boolean;
  error: string | null;
  setRole: (role: Role) => void;
  load: () => Promise<void>;
  create: (title: string, description: string) => Promise<void>;
  setStatus: (id: string, status: Status) => Promise<void>;
}

const demoEmail: Record<Role, string> = {
  Requester: "alice.requester@itg.local",
  Agent: "sam.agent@itg.local",
  Admin: "ada.admin@itg.local",
};

export const useStore = create<State>((set, get) => ({
  session: { email: demoEmail.Requester, role: "Requester" },
  tickets: [],
  audit: [],
  loading: false,
  error: null,

  setRole: (role) => {
    set({ session: { email: demoEmail[role], role }, tickets: [], audit: [] });
    void get().load();
  },

  load: async () => {
    const { session } = get();
    set({ loading: true, error: null });
    try {
      const [list, audit] = await Promise.all([
        api.listTickets(session),
        session.role === "Admin" ? api.audit(session) : Promise.resolve([] as AuditEntry[]),
      ]);
      set({ tickets: list.items, audit, loading: false });
    } catch (e) {
      set({ loading: false, error: (e as Error).message });
    }
  },

  create: async (title, description) => {
    await api.createTicket(get().session, title, description);
    await get().load();
  },

  setStatus: async (id, status) => {
    try {
      await api.setStatus(get().session, id, status);
      await get().load();
    } catch (e) {
      set({ error: (e as Error).message });
    }
  },
}));
