import { useState } from 'react';
import type { FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { ErrorBanner } from '../components/ErrorBanner';
import { useAuth } from '../hooks/useAuth';
import { ApiError } from '../api/errors';

export function LoginPage() {
  const { login, loginAsGuest } = useAuth();
  const navigate = useNavigate();
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    if (!username.trim() || !password) {
      setError('יש למלא שם משתמש וסיסמה');
      return;
    }
    setBusy(true);
    try {
      const user = await login(username.trim(), password);
      navigate(user.memberType === 'parent' ? '/schedule' : '/my-area', { replace: true });
    } catch (err) {
      if (err instanceof ApiError) setError(err.explanation);
      else setError('שגיאה בהתחברות');
    } finally {
      setBusy(false);
    }
  }

  async function onGuest() {
    setError(null);
    setBusy(true);
    try {
      await loginAsGuest();
      navigate('/board', { replace: true });
    } catch (err) {
      if (err instanceof ApiError) setError(err.explanation);
      else setError('שגיאה בכניסה כאורח');
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="login-page">
      <form className="card login-card" onSubmit={onSubmit}>
        <h1>התחברות</h1>
        <ErrorBanner message={error} onClose={() => setError(null)} />
        <label>
          שם משתמש
          <input
            type="text"
            value={username}
            onChange={(e) => setUsername(e.target.value)}
            autoComplete="username"
          />
        </label>
        <label>
          סיסמה
          <input
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            autoComplete="current-password"
          />
        </label>
        <button type="submit" className="btn primary" disabled={busy}>
          {busy ? 'מתחבר...' : 'התחבר'}
        </button>
        <button type="button" className="btn" onClick={onGuest} disabled={busy}>
          כניסה כאורח — לוח היום (צפייה בלבד)
        </button>
      </form>
    </div>
  );
}
