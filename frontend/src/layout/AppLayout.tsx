import { Link, NavLink, Outlet } from 'react-router-dom';
import { useAuth } from '@/auth/AuthContext';

export function AppLayout() {
  const { session, logout } = useAuth();

  return (
    <div className="app-shell">
      <header className="topbar">
        <div className="topbar__left">
          <Link to="/dashboard" className="brand">
            <span className="brand__dot" />
            Helpdesk
          </Link>
          <nav className="menu">
            <NavLink to="/dashboard" className="menu__link">
              Dashboard
            </NavLink>
            {session?.role === 'Requester' && (
              <NavLink to="/tickets/new" className="menu__link">
                Create Ticket
              </NavLink>
            )}
            {session?.role === 'Admin' && (
              <NavLink to="/admin" className="menu__link">
                Admin
              </NavLink>
            )}
          </nav>
        </div>
        <div className="topbar__right">
          <div className="identity">
            <strong>{session?.email}</strong>
            <span>{session?.role}</span>
          </div>
          <button type="button" className="button button--ghost" onClick={logout}>
            Logout
          </button>
        </div>
      </header>
      <main className="main-content">
        <Outlet />
      </main>
    </div>
  );
}
