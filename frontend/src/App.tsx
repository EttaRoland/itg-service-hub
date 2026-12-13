import { useEffect, useState } from "react";
import { getMode } from "./api";
import { useStore } from "./store";
import { RoleSwitcher } from "./components/RoleSwitcher";
import { TicketForm } from "./components/TicketForm";
import { TicketList } from "./components/TicketList";
import { ChatPanel } from "./components/ChatPanel";
import { AuditPanel } from "./components/AuditPanel";

export default function App() {
  const { session, tickets, audit, loading, error, load, create, setStatus } = useStore();

  const [mode, setMode] = useState("");

  useEffect(() => {
    void load();
    void getMode().then(setMode);
  }, [load]);

  const isStaff = session.role !== "Requester";

  return (
    <>
      <a className="skip" href="#main">Skip to content</a>
      {(mode === "demo" || mode === "local") && (
        <p className="banner" role="note">
          Demo with sample data. Sign-in is simulated with the “Viewing as” menu. Please do not enter real information.
        </p>
      )}
      <header className="top">
        <h1>ITG Service Hub</h1>
        <RoleSwitcher />
      </header>

      <main id="main" className="layout">
        <section aria-labelledby="tickets-h" className="col">
          <h2 id="tickets-h">{isStaff ? "All requests" : "My requests"}</h2>
          <TicketForm onCreate={create} />
          {error && <p role="alert" className="error">{error}</p>}
          <TicketList tickets={tickets} loading={loading} canEdit={isStaff} onStatus={setStatus} />
          {session.role === "Admin" && <AuditPanel entries={audit} />}
        </section>

        <aside aria-labelledby="chat-h" className="col chat">
          <h2 id="chat-h">Ask the assistant</h2>
          <ChatPanel />
        </aside>
      </main>
    </>
  );
}
