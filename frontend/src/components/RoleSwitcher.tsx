import { useStore } from "../store";
import type { Role } from "../types";

// Demo-only control: lets you try each role without a Google account.
export function RoleSwitcher() {
  const { session, setRole } = useStore();
  return (
    <div className="who">
      <label htmlFor="role">Viewing as</label>
      <select id="role" value={session.role} onChange={(e) => setRole(e.target.value as Role)}>
        <option>Requester</option>
        <option>Agent</option>
        <option>Admin</option>
      </select>
      <span className="email">{session.email}</span>
    </div>
  );
}
