import { useState } from 'react';
import { membersApi } from '../api';
import { ApiError } from '../api/errors';
import { ErrorBanner } from '../components/ErrorBanner';
import { useMembers } from '../hooks/useData';
import type { Member } from '../types';

const currentYear = new Date().getFullYear();

export function ChildrenAdmin() {
  const [search, setSearch] = useState('');
  const { members, loading, error: loadError, reload } = useMembers(search, 'child');
  const [editingId, setEditingId] = useState<number | null>(null);
  const [fullName, setFullName] = useState('');
  const [birthYear, setBirthYear] = useState(String(currentYear - 10));
  const [password, setPassword] = useState('');
  const [isActive, setIsActive] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  function resetForm() {
    setEditingId(null);
    setFullName('');
    setBirthYear(String(currentYear - 10));
    setPassword('');
    setIsActive(true);
  }

  function startEdit(member: Member) {
    setEditingId(member.id);
    setFullName(member.fullName);
    setBirthYear(String(member.birthYear));
    setPassword('');
    setIsActive(member.isActive);
    setError(null);
    setSuccess(null);
  }

  async function saveChild() {
    setError(null);
    setSuccess(null);

    if (!fullName.trim()) {
      setError('יש להזין שם');
      return;
    }

    const year = Number(birthYear);
    if (!Number.isInteger(year) || year < 1930 || year > currentYear) {
      setError('יש להזין שנת לידה תקינה');
      return;
    }

    try {
      if (editingId === null) {
        if (!password) {
          setError('יש להזין סיסמה ראשונית לילד');
          return;
        }
        await membersApi.create({
          fullName: fullName.trim(),
          birthYear: year,
          memberType: 'child',
          password,
        });
        setSuccess('הילד נוסף בהצלחה');
      } else {
        await membersApi.update(editingId, {
          fullName: fullName.trim(),
          birthYear: year,
          memberType: 'child',
          isActive,
          password: password || undefined,
        });
        setSuccess('פרטי הילד עודכנו');
      }
      resetForm();
      reload();
    } catch (err) {
      setError(err instanceof ApiError ? err.explanation : 'שגיאה בשמירת הילד');
    }
  }

  return (
    <div className="page">
      <div className="page-head">
        <h1>ניהול ילדים</h1>
      </div>

      <ErrorBanner message={loadError || error} onClose={() => setError(null)} />
      {success && <div className="success-banner">{success}</div>}

      <div className="card children-editor">
        <h2>{editingId === null ? 'הוספת ילד' : 'עריכת ילד'}</h2>
        <div className="form-grid">
          <label>
            שם הילד
            <input
              type="text"
              value={fullName}
              onChange={(e) => setFullName(e.target.value)}
              placeholder="הזן שם מלא"
            />
          </label>
          <label>
            שנת לידה
            <input
              type="number"
              min="1930"
              max={currentYear}
              value={birthYear}
              onChange={(e) => setBirthYear(e.target.value)}
            />
          </label>
          <label>
            {editingId === null ? 'סיסמה ראשונית' : 'סיסמה חדשה (אופציונלי)'}
            <input
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              placeholder={editingId === null ? 'הזן סיסמה' : 'השאר ריק לשמירת הסיסמה'}
              autoComplete="new-password"
            />
          </label>
          {editingId !== null && (
            <label className="checkbox">
              <input
                type="checkbox"
                checked={isActive}
                onChange={(e) => setIsActive(e.target.checked)}
              />
              חשבון פעיל
            </label>
          )}
        </div>
        <div className="row-actions">
          <button type="button" className="btn primary" onClick={saveChild}>
            {editingId === null ? 'הוסף ילד' : 'שמור שינויים'}
          </button>
          {editingId !== null && (
            <button type="button" className="btn" onClick={resetForm}>ביטול</button>
          )}
        </div>
      </div>

      <div className="filters card">
        <label>
          חיפוש ילד
          <input
            type="text"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="שם הילד"
          />
        </label>
      </div>

      <div className="card children-table-card">
        {loading ? (
          <p className="muted">טוען ילדים...</p>
        ) : (
          <table className="data-table">
            <thead>
              <tr>
                <th>שם</th>
                <th>שנת לידה</th>
                <th>סטטוס</th>
                <th>פעולות</th>
              </tr>
            </thead>
            <tbody>
              {members.length === 0 ? (
                <tr>
                  <td colSpan={4} className="empty-cell">לא נמצאו ילדים</td>
                </tr>
              ) : members.map((member) => (
                <tr key={member.id}>
                  <td><strong>{member.fullName}</strong></td>
                  <td>{member.birthYear}</td>
                  <td>
                    <span className={member.isActive ? 'badge ok' : 'badge bad'}>
                      {member.isActive ? 'פעיל' : 'לא פעיל'}
                    </span>
                  </td>
                  <td>
                    <button type="button" className="btn" onClick={() => startEdit(member)}>
                      עריכה
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </div>
  );
}
