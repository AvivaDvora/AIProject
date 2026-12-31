import { Navigate, Route, Routes, useLocation, useNavigate } from 'react-router-dom';
import type { ReactNode } from 'react';
import { useAuth } from './hooks/useAuth';
import { AssignmentForm } from './pages/AssignmentForm';
import { GuestBoard } from './pages/GuestBoard';
import { LoginPage } from './pages/LoginPage';
import { MyArea } from './pages/MyArea';
import { RolesAdmin } from './pages/RolesAdmin';
import { ScheduleBoard } from './pages/ScheduleBoard';
import { SlotForm } from './pages/SlotForm';
import { ChildrenAdmin } from './pages/ChildrenAdmin';

function RequireAuth({ children }: { children: ReactNode }) {
  const { user, loading } = useAuth();
  if (loading) return <p className="loading">טוען...</p>;
  if (!user) return <Navigate to="/login" replace />;
  return <>{children}</>;
}

function RequireParent({ children }: { children: ReactNode }) {
  const { user } = useAuth();
  if (user?.memberType !== 'parent') return <Navigate to="/my-area" replace />;
  return <>{children}</>;
}

function Layout({ children }: { children: ReactNode }) {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  const isActive = (path: string) => location.pathname === path;

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <button type="button" className="brand" onClick={() => navigate('/board')}>
          <span className="brand-mark">✦</span>
          <span>סידור עזרה</span>
        </button>

        <nav className="side-nav" aria-label="ניווט ראשי">
          {user?.memberType === 'parent' && (
            <>
              <button
                type="button"
                className={isActive('/schedule') ? 'active' : ''}
                onClick={() => navigate('/schedule')}
              >
                <span className="nav-icon">◷</span>
                לוח סידור
              </button>
              <button
                type="button"
                className={isActive('/roles') ? 'active' : ''}
                onClick={() => navigate('/roles')}
              >
                <span className="nav-icon">☆</span>
                תפקידים והסמכות
              </button>
              <button
                type="button"
                className={isActive('/children') ? 'active' : ''}
                onClick={() => navigate('/children')}
              >
                <span className="nav-icon">♙</span>
                ניהול ילדים
              </button>
            </>
          )}
          <button
            type="button"
            className={isActive('/board') ? 'active' : ''}
            onClick={() => navigate('/board')}
          >
            <span className="nav-icon">□</span>
            לוח היום
          </button>
          {user?.memberType === 'child' && (
            <button
              type="button"
              className={isActive('/my-area') ? 'active' : ''}
              onClick={() => navigate('/my-area')}
            >
              <span className="nav-icon">◉</span>
              האזור שלי
            </button>
          )}
        </nav>

        <div className="sidebar-footer">
          <div className="sidebar-profile">
            <span className="avatar">{user?.fullName?.trim().charAt(0) || 'א'}</span>
            <div>
              <strong>{user?.fullName}</strong>
              <small>{user?.memberType === 'parent' ? 'מנהל' : 'משתמש'}</small>
            </div>
          </div>
          <button
            type="button"
            className="sidebar-logout"
            onClick={() => {
              logout();
              navigate('/login');
            }}
          >
            יציאה
          </button>
        </div>
      </aside>

      <main className="main-content">{children}</main>
    </div>
  );
}

export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route
        path="/board"
        element={
          <RequireAuth>
            <Layout>
              <GuestBoard />
            </Layout>
          </RequireAuth>
        }
      />
      <Route
        path="/schedule"
        element={
          <RequireAuth>
            <RequireParent>
              <Layout>
                <ScheduleBoard />
              </Layout>
            </RequireParent>
          </RequireAuth>
        }
      />
      <Route
        path="/assign"
        element={
          <RequireAuth>
            <RequireParent>
              <Layout>
                <AssignmentForm />
              </Layout>
            </RequireParent>
          </RequireAuth>
        }
      />
      <Route
        path="/slots/new"
        element={
          <RequireAuth>
            <RequireParent>
              <Layout>
                <SlotForm />
              </Layout>
            </RequireParent>
          </RequireAuth>
        }
      />
      <Route
        path="/roles"
        element={
          <RequireAuth>
            <RequireParent>
              <Layout>
                <RolesAdmin />
              </Layout>
            </RequireParent>
          </RequireAuth>
        }
      />
      <Route
        path="/my-area"
        element={
          <RequireAuth>
            <Layout>
              <MyArea />
            </Layout>
          </RequireAuth>
        }
      />
      <Route
        path="/children"
        element={
          <RequireAuth>
            <RequireParent>
              <Layout>
                <ChildrenAdmin />
              </Layout>
            </RequireParent>
          </RequireAuth>
        }
      />
      <Route path="*" element={<Navigate to="/login" replace />} />
    </Routes>
  );
}
