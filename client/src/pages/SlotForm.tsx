import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { slotsApi } from '../api';
import { ApiError } from '../api/errors';
import { ErrorBanner } from '../components/ErrorBanner';
import { useRoles } from '../hooks/useData';

export function SlotForm() {
  const navigate = useNavigate();
  const { roles } = useRoles('');
  const [slotDate, setSlotDate] = useState('');
  const [startTime, setStartTime] = useState('09:00');
  const [endTime, setEndTime] = useState('10:30');
  const [roleId, setRoleId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function onSubmit() {
    setError(null);
    if (!slotDate) {
      setError('יש לבחור תאריך');
      return;
    }
    if (roleId === null) {
      setError('יש לבחור תפקיד');
      return;
    }
    if (endTime <= startTime) {
      setError('שעת הסיום חייבת להיות אחרי שעת ההתחלה');
      return;
    }
    setBusy(true);
    try {
      await slotsApi.create({ slotDate, startTime, endTime, roleId });
      navigate('/schedule');
    } catch (err) {
      setError(err instanceof ApiError ? err.explanation : 'שגיאה ביצירת המשבצת');
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="page">
      <div className="page-head">
        <h1>משבצת חדשה</h1>
        <button type="button" className="btn" onClick={() => navigate('/schedule')}>
          חזרה ללוח
        </button>
      </div>

      <ErrorBanner message={error} onClose={() => setError(null)} />

      <div className="card form-card">
        <label>
          תאריך
          <input type="date" value={slotDate} onChange={(e) => setSlotDate(e.target.value)} />
        </label>
        <label>
          שעת התחלה
          <input type="time" value={startTime} onChange={(e) => setStartTime(e.target.value)} />
        </label>
        <label>
          שעת סיום
          <input type="time" value={endTime} onChange={(e) => setEndTime(e.target.value)} />
        </label>
        <label>
          תפקיד
          <select
            value={roleId ?? ''}
            onChange={(e) => setRoleId(e.target.value ? Number(e.target.value) : null)}
          >
            <option value="">בחר תפקיד</option>
            {roles.map((r) => (
              <option key={r.id} value={r.id}>
                {r.name}
              </option>
            ))}
          </select>
        </label>
        <button type="button" className="btn primary" onClick={onSubmit} disabled={busy}>
          {busy ? 'יוצר...' : 'צור משבצת'}
        </button>
      </div>
    </div>
  );
}
